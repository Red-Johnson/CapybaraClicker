# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

세로 화면(1080×2400) 2D 클리커다. 카피바라를 눌러 골드를 벌고, 골드로 업그레이드를 산다. Unity 6000.3.22f1과 URP 2D Renderer를 기준으로 하며(`ProjectSettings/ProjectVersion.txt`, `Assets/Settings/Renderer2D.asset`), 씬은 `Assets/00_Scene/GameScene.unity` 하나다.

## 범위

- 만드는 것: 카피바라 클릭, 오리 자동 공격, 골드와 젬, 손맛 연출과 대미지 플로터, 업그레이드 5종, 타격 피드백(DamageFloater·BubbleBurst) 오브젝트 풀링, 이메일 로그인과 회원가입, 출석체크 7칸, 게임 서버 저장
- 만들지 않는 것: 피버, 동료 3종과 동료 탭, 상점·결제·광고, 룰렛·퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면
- 요청에 없는 기능은 추가하지 않는다.

## 용어

| 기획의 말 | 코드 이름 |
| --- | --- |
| 카피바라 | Capybara |
| 오리의 자동 공격 | AutoClicker |
| 골드·젬 | CurrencyType.Gold, CurrencyType.Gem |
| 재화 | Currency |
| 클릭 파워·자동 파워 | ClickPower, AutoPower |
| 업그레이드 | UpgradeType, UpgradeSpec |
| 계정 | Account, PlayerId |
| 출석 | AttendanceManager |

## 파일 자리

- 새 에셋은 Assets 아래의 번호 폴더에 둔다. 스크립트는 `Assets/01_Script`, 기획 값은 `Assets/07_Data`에 둔다.
- 프리팹은 `Assets/02_Prefab`의 Ingame(Stage, Capybara, Duck, DamageFloater)과 UI(HUD, UI_UpgradeItem, UI_Login, UI_AttendancePopup)로 나눈다. `Assets/04_Animation`의 클립과 Animator Controller는 요청 없이 고치지 않는다.
- GameScene의 Hierarchy는 `--- Manager ---`, `--- Click ---`, `--- Game ---`, `--- UI ---` 네 묶음이다. 새 오브젝트도 맞는 묶음 아래에 둔다. Main Camera와 Global Light 2D는 묶음 밖에, BGM은 Manager 아래에, EventSystem은 UI 아래에 둔다.
- Stage, Capybara, Duck 프리팹은 `--- Game ---` 아래에 둔다. Capybara의 루트에 Box Collider 2D가 있고 자식 Visual에 Sprite Renderer와 Animator가 있다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다. 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고 `.meta` 파일은 에셋과 함께 관리한다.

## 인게임 구조

타격 한 번이 일어나는 흐름은 아래 한 줄이다.

`Clicker`(손) 또는 `AutoClicker`(오리) → `Capybara.Hit(damage, hitPosition, clickType)` → `GameManager.AddGold` + 모든 `IFeedback.Play(ClickInfo)`

- **타격 입구:** 카피바라를 때리는 길은 `Capybara.Hit` 하나다. `Clicker`는 포인터를 뗀 위치에 카피바라 콜라이더가 있을 때 `ClickType.Manual`로, `AutoClicker`는 간격마다 `ClickType.Auto`로 부른다. 새 타격 수단도 `Hit`를 거치게 한다.
- **ClickInfo:** 타격 정보(`Damage`, `HitPosition`, `ClickType`)를 담은 읽기 전용 구조체다. 피드백은 이 값만 보고 연출한다.
- **골드 처리:** `Hit`가 `GameManager.AddGold`를 부르고, 값이 바뀌면 `OnCurrencyChanged`로 알린다. UI(`UI_Currency` 등)는 이 이벤트를 구독해 갱신한다.
- **피드백:** `Capybara`가 `Awake`에서 `GetComponentsInChildren<IFeedback>()`로 자식 피드백을 모아 `Hit`마다 `Play`를 부른다. 피드백은 Capybara의 자식 오브젝트에 컴포넌트로 붙이고, 새 피드백이 생겨도 `Capybara`는 고치지 않는다.
- **피드백 규칙:** 피드백은 연출만 한다. 골드나 게임 데이터를 바꾸지 않고, 다른 피드백·`Capybara`·`GameManager`를 참조하지 않는다. 손 클릭에만 쓸 연출은 `ClickType.Manual`일 때만 재생한다.
- **현재 피드백:** `ScaleFeedback`(움찔), `FlashFeedback`(번쩍), `SoundFeedback`(소리), `CameraShakeFeedback`(카메라 흔들기), `DamageFloaterFeedback`(대미지 숫자), `BubbleBurstFeedback`(거품, 손 클릭만).
- **오브젝트 풀링:** 타격마다 생기는 `DamageFloater`와 `Bubble`은 `DamageFloaterFeedback`과 `BubbleBurstFeedback`이 각자 `ObjectPool<T>`로 재사용한다. 풀 오브젝트는 Capybara의 연출(스케일, 흔들림)을 받지 않도록 `--- Game ---` 아래 `Pool`에 둔다. 풀 오브젝트는 `Destroy` 대신 풀에 돌려주고, 꺼내 쓸 때마다 상태(위치, 스케일, 알파)를 처음 값으로 되돌린다.
- **그리는 순서(Sorting Order):** Stage 장식 Bubble 5 → Capybara 10 → 거품 효과(`Bubble` 프리팹) 15 → `DamageFloater` 20 순으로 위에 그려진다. 새 연출 오브젝트는 이 순서를 지켜서 정한다.

## UI

- 제공 UI 프리팹과 자식 이름을 그대로 사용한다. 코드로 UI를 새로 만들지 않는다.
- uGUI(`com.unity.ugui` 2.0.0)와 TextMeshPro를 사용한다. 기본 TMP 글꼴 대신 `Assets/06_Font`의 LILITAONE-REGULAR와 ONE-Mobile-POP SDF 에셋을 쓰고 세로 화면에서 배치를 확인한다.

## 입력

- 신형 Input System(`com.unity.inputsystem` 1.20.0)만 쓴다. 누름은 `Pointer.current`로 받고 `Input.GetMouseButtonDown`은 쓰지 않는다.
- 액션 파일은 `Assets/Settings/InputSystem_Actions.inputactions`다. uGUI의 EventSystem에는 `InputSystemUIInputModule`을 쓴다.

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.

| 대상 | 규칙 | 예 |
| --- | --- | --- |
| 클래스·메서드·프로퍼티·이벤트 | PascalCase | Capybara, Hit, ClickPower |
| private 필드 | _camelCase | _clickPower |
| 매개변수·지역 변수 | camelCase | damage |
| const·static readonly | PascalCase | MaxLevel |
| 인터페이스 | I + PascalCase | IFeedback |
| 들여쓰기 | 공백 4칸 | |
| 중괄호 | 새 줄에서 연다 | |

Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드를 쓰지 않는다.
- `Awake`, `Update` 같은 Unity 메서드에도 `private`을 적는다.
- 코드에 한국어 주석을 단다. 클래스 위에 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다.
- 싱글톤이 필요한 MonoBehaviour는 `SingletonBehaviour<T>`(`Assets/01_Script/Core/SingletonBehaviour.cs`)를 상속해서 만든다. `static Instance`와 `Awake`의 중복 제거 로직을 클래스마다 직접 쓰지 않는다. `Awake`가 더 필요하면 `protected override void Awake()`에서 `base.Awake()`를 먼저 호출한다.
- 매니저는 UI를 모른다. 매니저(GameManager 등)는 UI 클래스나 TextMeshPro 같은 UI 타입을 참조하지 않는다. 값이 바뀌면 `event Action`(예: `OnCurrencyChanged`)으로 알리고, UI가 그 이벤트를 구독해 스스로 갱신한다. UI는 `Update`에서 매 프레임 값을 읽지 않는다.
- 함수를 나눌 때 재활용하지 않는 코드는 과도하게 추상화하지 않는다. 분리는 1~2단계까지만 하고, 그 이상 쪼개지 않는다.

## 작업 방식

- 요청받은 범위 밖의 파일을 고치지 않는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.
- 커밋과 푸시는 작업 단위별로 나눈다. 한 커밋에는 하나의 목적만 담고(예: Skill 추가, 스크립트 추가, 씬 연결), 서로 다른 작업의 파일을 한 커밋에 섞지 않는다. 스크립트와 그 `.meta`는 함께 묶는다. 커밋을 모두 만든 뒤 한 번에 푸시한다.
- 커밋 메시지는 `feat:`, `fix:`, `refactor:`, `chore:` 접두사와 한국어 요약 한 줄로 쓴다.
- 작업 트리에 내가 만들지 않은 변경이 있으면 diff를 열어 내용을 확인하고, 별도 커밋으로 분리해 알린다.
