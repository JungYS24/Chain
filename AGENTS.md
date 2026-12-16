# AGENTS.md — CHAIN

이 파일은 코딩 에이전트가 이 레포에서 작업할 때 따르는 규칙입니다.
사람이 읽는 개요는 `README.md`, 환경 세팅은 `docs/SETUP.md`, 프로토 범위는 `docs/PROTOTYPE_SCOPE.md`를 보세요.

## 1. 프로젝트 한 줄 요약

CHAIN은 Rain World를 참고한 2D 생존 플랫포머입니다. 2인 인디팀(개발 정윤성, 아트·기획 이승준)이 Steam 출시를 목표로 만듭니다.
지금 단계는 **프로토타입**입니다. 목표는 "구역 1개에서 나가서 모으고, 간접 징후를 읽고, 제때 피난처로 돌아와 동면하는 한 주기가 재미있는가"를 검증하는 것입니다.

## 2. 환경

- 엔진: **Unity 6000.3.11f1** (프로토가 끝날 때까지 버전 고정, 업그레이드 금지)
- 렌더 파이프라인: URP 2D
- 언어: C# (Unity 기본 .NET 프로필)
- 필수 패키지: Input System, 2D Tilemap, Cinemachine, Test Framework
- Unity 프로젝트 루트 = 레포 루트 (`Assets/`, `Packages/`, `ProjectSettings/`가 루트에 있음)

## 3. 폴더 구조

```
Assets/
  _Project/                  # 우리 게임 에셋은 전부 여기 (서드파티와 분리)
    Scripts/
      Core/                  # 순수 C# 규칙 (UnityEngine 참조 금지) → Chain.Core.asmdef
        Cycle/               #   주기 타이머, 상태 머신
        Resources/           #   먹이, 페닐에틸아민, 소지/보관 규칙
        Shelter/             #   동면 판정
        Death/               #   사망·복귀 규칙
      Runtime/               # MonoBehaviour, Unity 연동 → Chain.Runtime.asmdef
        Player/              #   키네마틱 컨트롤러
        Camera/              #   방 단위 고정 카메라
        Rooms/               #   방 전환, 변형 교체
        Signs/               #   간접 징후 (바람, 생물 귀소, 소리)
        Disaster/            #   고닉 재앙 연출·판정 연결
        Creatures/           #   위협 생물 AI
        Debug/               #   디버그 단축키
      Editor/                # 에디터 전용 툴 → Chain.Editor.asmdef
    Tests/
      EditMode/              # Core 단위 테스트 → Chain.Tests.EditMode.asmdef
      PlayMode/
    Data/                    # ScriptableObject 설정값 (튜닝 파라미터)
    Prefabs/
    Rooms/                   # 방 프리팹 (방 1개 = 프리팹 1개)
    Scenes/
    Art/                     # 이승준 담당 영역
    Audio/
    Settings/                # URP, Input Actions 등
Packages/
ProjectSettings/
docs/
```

## 4. 아키텍처 원칙

1. **게임 규칙은 `Core`에 순수 C#으로 둔다.** 주기, 자원, 동면 조건, 사망 규칙은 `UnityEngine`을 참조하지 않는다(`Chain.Core.asmdef`의 `noEngineReferences: true`). 연출을 갈아엎어도 규칙은 그대로 쓰기 위해서다.
2. **`Runtime`은 `Core`를 호출하고 이벤트를 듣는다.** `Core` → `Runtime` 방향 참조는 금지.
3. **시간은 주입한다.** `Core`는 `Time.deltaTime`을 직접 읽지 않고 `Tick(float dt)`로 받는다. 그래야 테스트와 디버그 빨리감기가 쉽다.
4. **튜닝 값은 ScriptableObject로.** 점프 높이, 주기 길이, 동면 최소치 같은 숫자를 코드에 하드코딩하지 않는다. 기본값은 `docs/PROTOTYPE_SCOPE.md`의 값을 쓴다.
5. **주기 단계 변화는 이벤트로 알린다.** 바람·생물·소리는 각자 이벤트를 구독해 반응한다. 서로 직접 참조하지 않는다.
6. **플레이어에게 숫자를 보여주지 않는다.** 남은 시간 UI, 타이머 표시를 만들지 않는다. (디버그 오버레이는 예외, 빌드에서는 꺼짐)
7. **물리는 키네마틱 컨트롤러.** 주인공 이동은 `Rigidbody2D` 동역학에 맡기지 않고 직접 충돌 처리한다.

## 5. 코딩 컨벤션

- 네임스페이스: `Chain.Core.*`, `Chain.Runtime.*`, `Chain.Editor.*`, `Chain.Tests.*` (폴더 구조와 일치)
- 이름: 클래스·메서드·프로퍼티 `PascalCase`, 지역 변수·매개변수 `camelCase`, private 필드 `_camelCase`, 상수 `PascalCase`
- 인스펙터 노출은 `public` 필드 대신 `[SerializeField] private`
- 한 파일에 public 타입 하나, 파일명 = 타입명
- `GameObject.Find`, `FindObjectOfType` 계열, 문자열 기반 `SendMessage` 금지. 참조는 인스펙터 연결 또는 생성자 주입
- `Update`에서 매 프레임 할당(`new`, LINQ, 문자열 결합) 금지
- 코드 주석과 커밋 메시지는 한국어 OK. 식별자는 영어
- 게임 용어는 아래 표의 영어 이름으로 통일한다

| 한국어 | 코드 이름 |
|---|---|
| 주기 | `Cycle` |
| 활동 시간 | `ActivePhase` |
| 징후 (1·2·3단계) | `Sign`, `SignStage` |
| 고닉 재앙 | `Disaster` |
| 피난처 / 타나토스 지부 | `Shelter` |
| 동면 | `Hibernation` |
| 먹이 | `Food` |
| 페닐에틸아민 | `Phenethylamine` |
| 이상세계 | `IdealWorld` |
| 헤데라 박사 | `DrHedera` |
| 타나토스 제야구역 | `ThanatosJeyaZone` |
| 방 / 방 변형 | `Room`, `RoomVariant` |

## 6. 에이전트 작업 규칙

- **Unity 에디터를 실행할 수 없다고 가정한다.** 그래서 아래를 지킨다.
  - `.unity`, `.prefab`, `.asset` YAML을 직접 고치지 않는다. 씬·프리팹 작업이 필요하면 "사람이 에디터에서 할 일" 목록으로 PR 설명에 적는다.
  - `.meta` 파일을 손으로 만들거나 GUID를 바꾸지 않는다. 새 `.cs` 파일의 `.meta`는 사람이 에디터를 열 때 생성되고 함께 커밋한다.
  - `ProjectSettings/`, `Packages/manifest.json`은 요청받았을 때만 수정한다.
- **`Core` 코드는 테스트와 함께.** `Core`에 규칙을 추가하면 `Tests/EditMode`에 NUnit 테스트를 같이 쓴다.
- **범위 밖 기능을 만들지 않는다.** `docs/PROTOTYPE_SCOPE.md`의 "제외" 목록(스토리, 이상세계 탐험, 전투, 인벤토리 확장 등)은 요청이 있어도 먼저 확인한다.
- **작업 단위는 작게.** 한 PR = 기능 하나. 브랜치 이름은 `feat/…`, `fix/…`, `chore/…`, `docs/…`.
- **프로젝트 공통 표준** Git 커밋 제목, 본문, 작성자 및 공동 저자 등 모든 커밋 메타데이터에 자동화 도구 사용 내역을 기재하지 않는다. 도구의 공동 저자 표기나 자동 생성 서명을 추가하지 않는다.
- **커밋 메시지**: `feat(cycle): 활동 → 징후 단계 상태 머신 추가` 처럼 `type(scope): 요약`.
- **Art/, Audio/ 폴더의 바이너리는 건드리지 않는다.** (이승준 담당, Git LFS 관리)
- **비공개 설정 자료를 레포에 넣지 않는다.** 특히 고유문자 관련 자료는 외부 유출 금지다.

## 7. 확인 방법

- 사람이 Unity에서: `Window > General > Test Runner > EditMode > Run All`
- CLI(로컬에 Unity가 있을 때):
  ```
  Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults ./TestResults/editmode.xml -quit
  ```
- PR 설명에는 무엇을 바꿨는지, 어떻게 확인했는지(또는 에디터에서 확인이 필요한 항목)를 적는다.
