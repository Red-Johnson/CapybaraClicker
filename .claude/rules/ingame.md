---
paths:
  - "Assets/01_Script/Ingame/**"
  - "Assets/01_Script/UI/**"
---

## 인게임 구조

타격 한 번이 일어나는 흐름은 아래 한 줄이다.

`Clicker`(손) 또는 `AutoClicker`(오리) → `Capybara.Hit(damage, hitPosition, clickType)` → `CurrencyManager.Add` + 모든 `IFeedback.Play(ClickInfo)`

- **타격 입구:** 카피바라를 때리는 길은 `Capybara.Hit` 하나다. `Clicker`는 포인터를 뗀 위치에 카피바라 콜라이더가 있을 때 `ClickType.Manual`로, `AutoClicker`는 간격마다 `ClickType.Auto`로 부른다. 새 타격 수단도 `Hit`를 거치게 한다.
- **ClickInfo:** 타격 정보(`Damage`, `HitPosition`, `ClickType`)를 담은 읽기 전용 구조체다. 피드백은 이 값만 보고 연출한다.
- **골드 처리:** `Hit`가 `CurrencyManager.Add(new Currency(CurrencyType.Gold, damage))`를 부르고, 값이 바뀌면 `OnCurrencyChanged(CurrencyType)`로 알린다. UI(`UI_Currency` 등)는 이 이벤트를 구독해 갱신한다.
- **피드백:** `Capybara`가 `Awake`에서 `GetComponentsInChildren<IFeedback>()`로 자식 피드백을 모아 `Hit`마다 `Play`를 부른다. 피드백은 Capybara의 자식 오브젝트에 컴포넌트로 붙이고, 새 피드백이 생겨도 `Capybara`는 고치지 않는다.
- **피드백 규칙:** 피드백은 연출만 한다. 골드나 게임 데이터를 바꾸지 않고, 다른 피드백·`Capybara`·`GameManager`·`CurrencyManager`를 참조하지 않는다. 손 클릭에만 쓸 연출은 `ClickType.Manual`일 때만 재생한다.
- **현재 피드백:** `ScaleFeedback`(움찔), `FlashFeedback`(번쩍), `SoundFeedback`(소리), `CameraShakeFeedback`(카메라 흔들기), `DamageFloaterFeedback`(대미지 숫자), `BubbleBurstFeedback`(거품, 손 클릭만).
- **오브젝트 풀링:** 타격마다 생기는 `DamageFloater`와 `Bubble`은 `DamageFloaterFeedback`과 `BubbleBurstFeedback`이 각자 `ObjectPool<T>`로 재사용한다. 풀 오브젝트는 Capybara의 연출(스케일, 흔들림)을 받지 않도록 `--- Game ---` 아래 `Pool`에 둔다. 풀 오브젝트는 `Destroy` 대신 풀에 돌려주고, 꺼내 쓸 때마다 상태(위치, 스케일, 알파)를 처음 값으로 되돌린다.
- **그리는 순서(Sorting Order):** Stage 장식 Bubble 5 → Capybara 10 → 거품 효과(`Bubble` 프리팹) 15 → `DamageFloater` 20 순으로 위에 그려진다. 새 연출 오브젝트는 이 순서를 지켜서 정한다.
