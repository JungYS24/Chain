# 개발 환경 세팅 (SETUP)

두 사람이 같은 환경에서 작업하기 위한 순서입니다. 위에서부터 한 번씩 따라 하면 됩니다.

## 1. 설치할 것

| 도구 | 버전 / 비고 |
|---|---|
| Unity Hub | 최신 |
| Unity Editor | **6000.3.11f1** 정확히 이 버전 (Hub > Installs > Install Editor > Archive에서 선택) |
| Git | 2.40 이상 |
| Git LFS | 3.x (`git lfs version`으로 확인) |
| IDE | Rider 또는 Visual Studio / VS Code + Unity 확장 |

Unity 모듈은 Windows Build Support(기본)만 있으면 됩니다. Steam 빌드는 프로토 이후에 다룹니다.

## 2. 레포 받기

```bash
git lfs install          # 컴퓨터당 한 번
git clone https://github.com/JungYS24/Chain.git
cd Chain
git lfs pull
```

## 3. 이동 코스 실행

Unity Hub에서 이 저장소 루트를 추가하고 Unity 6000.3.11f1로 연다.
패키지 복원이 끝나면 Assets/_Project/Scenes/Movement.unity를 열고 Play를 누른다.
Game 뷰에 포커스를 두고 조작한다. 이동 수치는 Assets/_Project/Data/Movement.asset에서 조정한다.

## 4. .gitignore / .gitattributes

- `.gitignore`: 레포에 이미 GitHub Unity 템플릿이 있습니다. 같이 드린 `gitignore.txt`는 거기에 OS·IDE 파일과 플레이 로그 폴더를 추가한 버전입니다.
- `.gitattributes`: 같이 드린 `gitattributes.txt`를 레포 루트에 `.gitattributes`로 저장하세요. 이미지·오디오·영상·폰트·PSD 등을 LFS로, Unity YAML 파일을 SmartMerge로 처리합니다.

**`.gitattributes`는 아트 파일을 처음 커밋하기 전에** 넣어야 합니다. 이미 일반 Git으로 올라간 바이너리는 `git lfs migrate`로 옮겨야 해서 번거롭습니다.

GitHub 무료 계정은 LFS 저장 용량과 월 대역폭에 한도가 있습니다(GitHub > Settings > Billing에서 확인). 아트가 쌓이면 추가 용량 구매나, 원본(PSD 등)은 레포 밖 드라이브에 보관하는 방식을 검토하세요.

## 5. 머지 툴 (UnityYAMLMerge)

씬·프리팹 충돌을 줄이기 위해 Unity가 제공하는 SmartMerge를 Git에 연결합니다. 각자 컴퓨터에서 한 번:

```bash
# Windows 예시 (경로는 설치 위치에 맞게)
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

macOS 경로: `/Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/Tools/UnityYAMLMerge`

## 6. 협업 규칙

- **같은 씬을 동시에 편집하지 않는다.** 방은 프리팹 단위(`Assets/_Project/Rooms/`)로 나누고 각자 다른 파일을 만진다.
- `main`에 직접 푸시하지 않고 브랜치 → PR → 상대방이 확인 후 머지.
- 브랜치 이름: `feat/…`, `fix/…`, `art/…`, `level/…`, `docs/…`
- 새 파일을 추가하면 `.meta`도 함께 커밋한다. `.meta` 없는 에셋, 에셋 없는 `.meta`는 금지.
- 주 1회 30분 정도 같이 빌드를 플레이하고 다음 주 할 일을 정한다.

## 7. 검증

Window > General > Test Runner에서 EditMode와 PlayMode를 각각 실행한다.
플레이테스트는 목표를 먼저 제시하지 않고 5분 이상 자발적으로 이동하는지 관찰한다.
조작이 막힌 위치와 매달림 해제, 착지, 방 전환에 대한 반응을 기록한다.

## 8. 레포 공개 범위 주의

현재 레포가 **Public**입니다. 기획 문서, 로어, 컨셉아트, 고유문자 자료를 올리기 전에 Private 전환을 검토하세요. (GitHub > Settings > General > Danger Zone > Change visibility)
