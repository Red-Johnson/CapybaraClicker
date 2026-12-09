# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 게임

세로 화면(1080×2400) 2D 클리커다. 카피바라를 눌러 골드를 벌고, 골드로 업그레이드를 산다. Unity 6000.3.22f1과 URP 2D Renderer를 기준으로 하며(`ProjectSettings/ProjectVersion.txt`, `Assets/Settings/Renderer2D.asset`), 씬은 `Assets/00_Scene/GameScene.unity` 하나다.

## 범위

- 만드는 것: 카피바라 클릭, 오리 자동 공격, 골드와 젬, 손맛 연출과 대미지 플로터, 업그레이드 5종, 타격 피드백(DamageFloater·BubbleBurst) 오브젝트 풀링, 이메일 로그인과 회원가입, 출석체크 7칸, 룰렛(하루 3회 무료), HUD 출석·룰렛 버튼의 RedDot(받을 수 있을 때 뜨는 작은 빨간 점), 게임 서버 저장
- 만들지 않는 것: 피버, 동료 3종과 동료 탭, 상점·결제·광고, 퀘스트, 랭킹·공지·펀챗, 소셜 로그인, 보너스 카피바라, 통계 화면
- 요청에 없는 기능은 추가하지 않는다.

## 용어


| 기획의 말          | 코드 이름                                              |
| -------------- | -------------------------------------------------- |
| 카피바라           | Capybara                                           |
| 오리의 자동 공격      | AutoClicker                                        |
| 골드·젬           | CurrencyType.Gold, CurrencyType.Gem                |
| 재화(종류+금액 값 객체) | Currency                                           |
| 재화 매니저         | CurrencyManager                                    |
| 재화 저장소         | ICurrencyRepository, PlayerPrefsCurrencyRepository |
| 클릭 파워·자동 파워    | ClickPower, AutoPower                              |
| 업그레이드          | UpgradeType, UpgradeSpec                           |
| 계정             | Account, PlayerId                                  |
| 출석             | AttendanceManager                                  |
| 룰렛             | Roulette, RouletteManager                          |


## 파일 자리

- 새 에셋은 Assets 아래의 번호 폴더에 둔다. 스크립트는 `Assets/01_Script`, 기획 값은 `Assets/07_Data`에 둔다.
- 프리팹은 `Assets/02_Prefab`의 Ingame(Stage, Capybara, Duck, DamageFloater)과 UI(HUD, UI_UpgradeItem, UI_Login, UI_AttendancePopup, UI_RoulettePopup, UI_RouletteButton)로 나눈다. `Assets/04_Animation`의 클립과 Animator Controller는 요청 없이 고치지 않는다.
- GameScene의 Hierarchy는 `--- Manager ---`, `--- Click ---`, `--- Game ---`, `--- UI ---` 네 묶음이다. 새 오브젝트도 맞는 묶음 아래에 둔다. Main Camera와 Global Light 2D는 묶음 밖에, BGM은 Manager 아래에, EventSystem은 UI 아래에 둔다.
- Stage, Capybara, Duck 프리팹은 `--- Game ---` 아래에 둔다. Capybara의 루트에 Box Collider 2D가 있고 자식 Visual에 Sprite Renderer와 Animator가 있다.
- Unity가 생성한 파일과 폴더(`*.csproj`, `*.sln`, `Library`, `Temp`, `Logs`, `UserSettings`)는 손으로 고치지 않는다. 씬·프리팹 수정과 에셋 이동은 Unity Editor에서 하고 `.meta` 파일은 에셋과 함께 관리한다.

## UI

- 제공 UI 프리팹과 자식 이름을 그대로 사용한다. 코드로 UI를 새로 만들지 않는다.
- uGUI(`com.unity.ugui` 2.0.0)와 TextMeshPro를 사용한다. 기본 TMP 글꼴 대신 `Assets/06_Font`의 LILITAONE-REGULAR와 ONE-Mobile-POP SDF 에셋을 쓰고 세로 화면에서 배치를 확인한다.

## 입력

- 신형 Input System(`com.unity.inputsystem` 1.20.0)만 쓴다. 누름은 `Pointer.current`로 받고 `Input.GetMouseButtonDown`은 쓰지 않는다.
- 액션 파일은 `Assets/Settings/InputSystem_Actions.inputactions`다. uGUI의 EventSystem에는 `InputSystemUIInputModule`을 쓴다.

## 코드 규칙

Microsoft .NET 코딩 컨벤션을 따른다.


| 대상                    | 규칙             | 예                         |
| --------------------- | -------------- | ------------------------- |
| 클래스·메서드·프로퍼티·이벤트      | PascalCase     | Capybara, Hit, ClickPower |
| private 필드            | \_camelCase    | \_clickPower              |
| 매개변수·지역 변수            | camelCase      | damage                    |
| const·static readonly | PascalCase     | MaxLevel                  |
| 인터페이스                 | I + PascalCase | IFeedback                 |
| 들여쓰기                  | 공백 4칸          |                           |
| 중괄호                   | 새 줄에서 연다       |                           |


Unity에서 더 지키는 것:

- 인스펙터로 내보낼 필드는 `[SerializeField] private _camelCase`로 쓴다. public 필드를 쓰지 않는다.
- `Awake`, `Update` 같은 Unity 메서드에도 `private`을 적는다.
- 코드에 한국어 주석을 단다. 클래스 위에 무엇을 하는 클래스인지 한 줄, 메서드 안에는 단계마다 한 줄을 적는다.
- 싱글톤이 필요한 MonoBehaviour는 `SingletonBehaviour<T>`(`Assets/01_Script/Core/SingletonBehaviour.cs`)를 상속해서 만든다. `static Instance`와 `Awake`의 중복 제거 로직을 클래스마다 직접 쓰지 않는다. `Awake`가 더 필요하면 `protected override void Awake()`에서 `base.Awake()`를 먼저 호출한다.
- 매니저는 UI를 모른다. 매니저(GameManager, CurrencyManager 등)는 UI 클래스나 TextMeshPro 같은 UI 타입을 참조하지 않는다. 값이 바뀌면 `event Action`(예: `OnCurrencyChanged`)으로 알리고, UI가 그 이벤트를 구독해 스스로 갱신한다. UI는 `Update`에서 매 프레임 값을 읽지 않는다.
- 함수를 나눌 때 재활용하지 않는 코드는 과도하게 추상화하지 않는다. 분리는 1~2단계까지만 하고, 그 이상 쪼개지 않는다.

## 재화

- 재화 값은 `Currency`(종류+금액, 불변 값 객체, `Outgame/Currency/Domain`)로 주고받는다. 매니저·UI·호출부는 `double`을 직접 다루지 않고 `new Currency(CurrencyType.Gold, damage)`처럼 만든다. 숫자를 `Currency`로 저절로 바꾸는 변환은 만들지 않는다.
- 잔액은 `CurrencyManager`만 들고 `Get(type)`, `Add(Currency)`, `TrySpend(Currency)`로 읽고 바꾼다. 바뀌면 `OnCurrencyChanged(CurrencyType)` 하나로 알린다.
- 저장은 `ICurrencyRepository`(`Save`/`Load`, `double` 기준) 구현체가 맡는다. 지금은 `PlayerPrefsCurrencyRepository`(키 `Currency_<종류>`)를 `CurrencyManager.Awake`에서 만들어 쓰며, 서버 저장으로 바꿀 때는 구현체만 교체한다.
- 새 재화 종류는 `CurrencyType`의 `Count` 앞에 넣는다. `Count`는 종류 개수라서 값으로 쓰지 않는다.

## 작업 방식

- 요청받은 범위 밖의 파일을 고치지 않는다.
- 코드를 고친 뒤에는 Console에 컴파일 오류가 없는지 확인한다.
- 커밋할 때 husky pre-commit이 .NET 서식(`Tools/Lint`)을 검사한다. 들여쓰기 4칸을 지키고 인터페이스 멤버에는 접근성 한정자를 쓰지 않는다. 막히면 우회하지 말고 서식을 고친다.
- 커밋과 푸시는 작업 단위별로 나눈다. 한 커밋에는 하나의 목적만 담고(예: Skill 추가, 스크립트 추가, 씬 연결), 서로 다른 작업의 파일을 한 커밋에 섞지 않는다. 스크립트와 그 `.meta`는 함께 묶는다. 커밋을 모두 만든 뒤 한 번에 푸시한다.
- 커밋 메시지는 `feat:`, `fix:`, `refactor:`, `chore:` 접두사와 한국어 요약 한 줄로 쓴다.
- 작업 트리에 내가 만들지 않은 변경이 있으면 diff를 열어 내용을 확인하고, 별도 커밋으로 분리해 알린다.



## 작업 사이클

`docs/features/{기능}/`의 작업 목록(`issues.md` 또는 `tasks.md`)은 한 작업씩 이 순서로 진행한다. 전용 스킬 없이 직접 진행한다.

1. 테스트: 작업의 「EditMode로 확인」 완료 조건을 확인하는 실패하는 테스트를 먼저 쓴다. 컴파일에 필요한 최소한의 stub만 둔다. 「EditMode로 확인」이 없는 작업은 이 단계를 건너뛴다.
2. 구현: 테스트가 모두 통과하는 만큼 구현한다.
3. 화면 연결과 Play 확인: 구현이 만들지 않은 화면(프리팹·씬 연결)을 이어 붙이고, 「Play로 확인」 완료 조건은 사람이 Play에서 본다.
4. `ac-verifier` 에이전트: 완료 조건을 따로 검증한다. 테스트 통과가 완료 조건 충족은 아니다.
5. 구조 정리: 테스트를 지키며 구조를 고친다. 테스트가 깨지면 바로 되돌린다.
6. 커밋: 위 "작업 방식"의 커밋 규칙을 따른다.

단계마다 사람이 결과를 본다. 사람이 부르지 않은 다음 단계를 스스로 시작하지 않는다.

완료 조건 검증이나 Play에서 빠진 곳이 나오면, EditMode 테스트로 확인할 수 있는 것은 실패하는 테스트부터 더한다(1단계로 돌아간다).