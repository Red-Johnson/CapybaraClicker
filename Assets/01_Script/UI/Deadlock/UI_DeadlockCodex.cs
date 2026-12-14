using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Deadlock 도감 화면. 영웅·아이템 탭과 슬롯 필터로 목록을 바꾸고, 카드를 누르면 상세를 연다
public class UI_DeadlockCodex : MonoBehaviour
{
    private static readonly Color SelectedColor = new(0.95f, 0.75f, 0.25f, 1f);
    private static readonly Color NormalColor = new(0.22f, 0.24f, 0.30f, 1f);

    [SerializeField] private Button _heroTabButton;
    [SerializeField] private Button _itemTabButton;
    [SerializeField] private GameObject _roleFilterRoot;
    [SerializeField] private Button[] _roleButtons;
    [SerializeField] private GameObject _slotFilterRoot;
    [SerializeField] private Button _weaponSlotButton;
    [SerializeField] private Button _vitalitySlotButton;
    [SerializeField] private Button _spiritSlotButton;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private int _columnCount = 4;
    [SerializeField] private float _heroCellHeight = 330f;
    [SerializeField] private float _itemCellHeight = 250f;
    [SerializeField] private UI_DeadlockCard _cardPrefab;
    [SerializeField] private TextMeshProUGUI _statusText;
    [SerializeField] private UI_DeadlockDetail _detail;
    [SerializeField] private UI_DeadlockDetail _abilityDetail;

    private CancellationToken _destroyToken;
    private int _requestId;
    private int _abilityRequestId;
    private string _currentSlot = DeadlockTextFormatter.WeaponSlot;

    // 선택된 영웅 역할. null이면 필터 없이 모든 영웅을 보여 준다
    private string _currentRole;

    private void Start()
    {
        // 오브젝트가 사라지면 진행 중인 요청도 멈추도록 취소 토큰을 만든다
        _destroyToken = this.GetCancellationTokenOnDestroy();

        // 역할 버튼을 DeadlockTextFormatter.HeroTypes 순서대로 연결한다
        for (int i = 0; i < _roleButtons.Length; i++)
        {
            string role = DeadlockTextFormatter.HeroTypes[i];
            _roleButtons[i].onClick.AddListener(() => ToggleRole(role));
        }

        // 탭과 슬롯 버튼을 연결한다
        _heroTabButton.onClick.AddListener(() => ShowHeroesAsync().Forget());
        _itemTabButton.onClick.AddListener(() => ShowItemsAsync(_currentSlot).Forget());
        _weaponSlotButton.onClick.AddListener(() => ShowItemsAsync(DeadlockTextFormatter.WeaponSlot).Forget());
        _vitalitySlotButton.onClick.AddListener(() => ShowItemsAsync(DeadlockTextFormatter.VitalitySlot).Forget());
        _spiritSlotButton.onClick.AddListener(() => ShowItemsAsync(DeadlockTextFormatter.SpiritSlot).Forget());

        // 상세 패널은 닫아 두고 영웅 목록부터 보여 준다
        _detail.Hide();
        ShowHeroesAsync().Forget();
    }

    // 역할 버튼을 눌렀을 때 그 역할만 보여 준다. 이미 선택된 역할을 다시 누르면 필터를 풀고 모든 영웅을 보여 준다
    private void ToggleRole(string role)
    {
        _currentRole = _currentRole == role ? null : role;
        ShowHeroesAsync().Forget();
    }

    // 영웅 목록을 받아 카드로 보여 준다
    private async UniTaskVoid ShowHeroesAsync()
    {
        // 1. 화면을 영웅 탭 상태로 바꾸고 이전 목록을 비운다
        int requestId = BeginLoad(_heroCellHeight, false);
        SetSelected(_heroTabButton, true);
        SetSelected(_itemTabButton, false);

        for (int i = 0; i < _roleButtons.Length; i++)
        {
            SetSelected(_roleButtons[i], DeadlockTextFormatter.HeroTypes[i] == _currentRole);
        }

        // 2. 영웅 목록을 받는다
        List<HeroDTO> heroes;

        try
        {
            heroes = await DeadlockApiClient.GetHeroesAsync(_destroyToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // 3. 그 사이 다른 탭을 눌렀으면 이 결과는 버린다
        if (requestId != _requestId)
        {
            return;
        }

        if (heroes == null)
        {
            _statusText.text = "영웅 목록을 받지 못했습니다.\n탭을 다시 눌러 주세요.";
            return;
        }

        // 4. 선택된 역할의 영웅만 골라 이름 가나다순으로 카드를 만든다 (역할을 고르지 않았으면 전부)
        _statusText.text = string.Empty;
        IEnumerable<HeroDTO> shown = heroes
            .Where(hero => _currentRole == null || hero.HeroType == _currentRole)
            .OrderBy(hero => hero.Name, StringComparer.Ordinal);

        foreach (HeroDTO hero in shown)
        {
            Color accent = DeadlockTextFormatter.ParseColor(hero.Colors?.StyleHex, Color.white);
            UI_DeadlockCard card = Instantiate(_cardPrefab, _grid.transform);
            card.Setup(hero.Name, DeadlockTextFormatter.HeroTypeLabel(hero.HeroType), accent,
                hero.Images?.IconHeroCard, () => OnHeroClick(hero, accent));
        }
    }

    // 슬롯에 맞는 아이템 목록을 받아 카드로 보여 준다
    private async UniTaskVoid ShowItemsAsync(string slotType)
    {
        // 1. 화면을 아이템 탭 상태로 바꾸고 이전 목록을 비운다
        _currentSlot = slotType;
        int requestId = BeginLoad(_itemCellHeight, true);
        SetSelected(_heroTabButton, false);
        SetSelected(_itemTabButton, true);
        SetSelected(_weaponSlotButton, slotType == DeadlockTextFormatter.WeaponSlot);
        SetSelected(_vitalitySlotButton, slotType == DeadlockTextFormatter.VitalitySlot);
        SetSelected(_spiritSlotButton, slotType == DeadlockTextFormatter.SpiritSlot);

        // 2. 아이템 목록을 받는다
        List<ItemDTO> items;

        try
        {
            items = await DeadlockApiClient.GetItemsAsync(slotType, _destroyToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // 3. 그 사이 다른 탭이나 슬롯을 눌렀으면 이 결과는 버린다
        if (requestId != _requestId)
        {
            return;
        }

        if (items == null)
        {
            _statusText.text = "아이템 목록을 받지 못했습니다.\n탭을 다시 눌러 주세요.";
            return;
        }

        // 4. 티어, 가격 순으로 정렬해 카드를 만든다
        _statusText.text = string.Empty;
        Color accent = DeadlockTextFormatter.SlotColor(slotType);

        foreach (ItemDTO item in items.OrderBy(item => item.ItemTier).ThenBy(item => item.Cost))
        {
            UI_DeadlockCard card = Instantiate(_cardPrefab, _grid.transform);
            card.Setup(item.Name, $"{item.ItemTier}티어 · 영혼 {item.Cost:N0}", accent,
                item.ShopImage ?? item.Image, () => OnItemClick(item, accent));
        }
    }

    // 새 목록을 받기 전에 화면을 정리하고, 이 요청의 번호를 돌려준다
    private int BeginLoad(float cellHeight, bool isItemTab)
    {
        // 1. 이전 카드를 지운다
        foreach (Transform child in _grid.transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // 2. 한 줄에 _columnCount개가 들어가도록 카드 너비를 화면 너비에서 계산한다 (영웅·아이템 공통)
        RectTransform content = (RectTransform)_grid.transform;
        float usableWidth = content.rect.width - _grid.padding.horizontal - _grid.spacing.x * (_columnCount - 1);
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = _columnCount;
        _grid.cellSize = new Vector2(Mathf.Floor(usableWidth / _columnCount), cellHeight);

        // 3. 탭에 맞는 필터 줄(영웅은 역할, 아이템은 슬롯)을 보이고 스크롤을 맨 위로 되돌린다
        _roleFilterRoot.SetActive(!isItemTab);
        _slotFilterRoot.SetActive(isItemTab);
        _scrollRect.verticalNormalizedPosition = 1f;
        _statusText.text = "불러오는 중...";

        // 4. 늦게 도착한 이전 요청을 가려낼 번호를 올린다
        _requestId++;
        return _requestId;
    }

    // 영웅 카드를 눌렀을 때 상세를 연다
    private void OnHeroClick(HeroDTO hero, Color accent)
    {
        _detail.Show(hero.Name, accent, DeadlockTextFormatter.BuildHeroHeader(hero, accent),
            DeadlockTextFormatter.BuildHeroBody(hero), hero.Images?.IconHeroCard);

        // 스킬은 따로 받아 와서 초상화 옆 아이콘 열에 채운다
        ShowAbilitiesAsync(hero, accent).Forget();
    }

    // 영웅의 스킬을 받아 상세 화면의 아이콘 열에 채운다
    private async UniTaskVoid ShowAbilitiesAsync(HeroDTO hero, Color accent)
    {
        // 1. 이 요청의 번호를 올리고, 아이콘 열을 받는 중 상태로 둔다
        _abilityRequestId++;
        int requestId = _abilityRequestId;
        _detail.BeginAbilities();

        // 2. 영웅의 스킬을 받는다
        List<AbilityDTO> abilities;

        try
        {
            abilities = await DeadlockApiClient.GetHeroAbilitiesAsync(hero, _destroyToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // 3. 그 사이 다른 영웅이나 아이템 상세를 열었으면 이 결과는 버린다
        if (requestId != _abilityRequestId)
        {
            return;
        }

        // 4. 받지 못했거나 스킬이 없으면 아이콘 열을 숨기고, 있으면 칸을 채운다
        if (abilities == null || abilities.Count == 0)
        {
            _detail.HideAbilities();
            return;
        }

        _detail.SetAbilities(abilities, accent, ability => OnAbilityClick(ability, accent));
    }

    // 스킬 아이콘을 눌렀을 때 스킬 상세 창을 연다
    private void OnAbilityClick(AbilityDTO ability, Color accent)
    {
        _abilityDetail.Show(ability.Name, accent, DeadlockTextFormatter.BuildAbilityHeader(ability),
            DeadlockTextFormatter.BuildAbilityBody(ability), ability.Image);
    }

    // 아이템 카드를 눌렀을 때 상세를 연다
    private void OnItemClick(ItemDTO item, Color accent)
    {
        // 받는 중이던 스킬 요청은 버린다
        _abilityRequestId++;
        _detail.Show(item.Name, accent, DeadlockTextFormatter.BuildItemHeader(item),
            DeadlockTextFormatter.BuildItemBody(item), item.ShopImage ?? item.Image);
    }

    // 버튼의 색으로 선택된 탭을 보여 준다
    private void SetSelected(Button button, bool selected)
    {
        button.image.color = selected ? SelectedColor : NormalColor;
    }
}
