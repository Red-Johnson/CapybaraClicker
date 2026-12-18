using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 업그레이드 한 줄(이름, 레벨, 효과, 비용, 구매 버튼)을 보여 주는 UI. 값이 바뀔 때만 갱신한다.
public class UI_UpgradeItem : MonoBehaviour
{
    private const string MaxCostText = "MAX";

    [SerializeField] private UpgradeType _upgradeType;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _descriptionText;
    [SerializeField] private TextMeshProUGUI _costText;
    [SerializeField] private Button _upgradeButton;

    private Upgrade _upgrade;

    private void Start()
    {
        // 1단계: 레벨, 재화, 스펙 테이블 이벤트를 구독한다. (모든 Awake가 끝난 뒤라 Instance가 안전하다)
        UpgradeManager.Instance.OnUpgradeChanged += HandleUpgradeChanged;
        UpgradeManager.Instance.OnSpecTableLoaded += Bind;
        CurrencyManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;

        // 2단계: 구매 버튼 클릭을 연결한다.
        _upgradeButton.onClick.AddListener(HandleClick);

        // 3단계: 스펙 테이블을 받기 전에는 구매할 수 없게 꺼 둔다. 받는 데 실패하면 계속 꺼져 있다.
        _upgradeButton.interactable = false;

        // 4단계: 이미 받았으면 바로 표시한다.
        if (UpgradeManager.Instance.IsLoaded)
        {
            Bind();
        }
    }

    // 스펙 테이블이 준비되면 내 종류의 업그레이드를 가져와 시작 값을 한 번 표시한다.
    private void Bind()
    {
        _upgrade = UpgradeManager.Instance.Get(_upgradeType);
        Refresh();
    }

    private void OnDestroy()
    {
        // 버튼 연결과 구독을 해제한다. 매니저가 이미 사라졌으면 해제할 것이 없다.
        _upgradeButton.onClick.RemoveListener(HandleClick);

        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradeChanged -= HandleUpgradeChanged;
            UpgradeManager.Instance.OnSpecTableLoaded -= Bind;
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
        }
    }

    private void Refresh()
    {
        // 1단계: 이름과 레벨을 바꾼다.
        _nameText.text = _upgrade.Name;
        _levelText.text = $"Lv.{_upgrade.Level}";

        // 2단계: 설명 형식에 지금 효과를 넣는다.
        _descriptionText.text = string.Format(_upgrade.DescriptionFormat, _upgrade.Effect.ToFormattedString());

        // 3단계: 비용을 바꾼다. 최대 레벨이면 비용 대신 MAX를 보여 준다.
        Currency cost = _upgrade.Cost;
        _costText.text = _upgrade.IsMaxLevel ? MaxCostText : cost.ToFormattedString();

        // 4단계: 최대 레벨이 아니고 잔액이 비용 이상일 때만 버튼을 켠다.
        _upgradeButton.interactable = !_upgrade.IsMaxLevel && CurrencyManager.Instance.Get(cost.Type) >= cost;
    }

    // 구매 버튼을 누르면 비용을 내고 레벨을 올린다.
    private void HandleClick()
    {
        // 1단계: 스펙 테이블을 받기 전이거나 최대 레벨이면 아무것도 하지 않는다.
        if (_upgrade == null || _upgrade.IsMaxLevel)
        {
            return;
        }

        // 2단계: 지금 레벨의 비용을 낸다. 잔액이 모자라면 멈춘다.
        if (!CurrencyManager.Instance.TrySpend(_upgrade.Cost))
        {
            return;
        }

        // 3단계: 레벨을 올린다. 변화는 OnUpgradeChanged로 화면이 알아서 갱신한다.
        UpgradeManager.Instance.TryLevelUp(_upgradeType);
    }

    // 내 종류의 레벨이 바뀔 때만 다시 그린다.
    private void HandleUpgradeChanged(UpgradeType type)
    {
        if (type == _upgradeType)
        {
            Refresh();
        }
    }

    // 잔액에 따라 버튼 상태가 달라지므로 재화가 바뀌면 다시 그린다.
    private void HandleCurrencyChanged(CurrencyType type)
    {
        // 스펙 테이블을 받기 전에는 그릴 값이 없다.
        if (_upgrade != null)
        {
            Refresh();
        }
    }
}
