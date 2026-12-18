# CHAIN (가제)

Rain World를 참고한 2D 생존 플랫포머. 2인 인디팀, Steam 출시 목표.

> 갓 태어난 개조형 생명체가 주기적으로 찾아오는 '고닉 재앙' 사이에서 먹이와 페닐에틸아민을 모아 타나토스 무인 지부로 돌아가 동면한다. 무엇도 직접 알려주지 않는다. 바람, 생물, 소리 같은 간접 징후로 배우고, 죽어서 배운다.

## 현재 단계

**프로토타입** — 구역 1개(타나토스 제야구역)에서 한 주기 루프가 재미있는지 검증합니다.
범위와 수치는 [`docs/PROTOTYPE_SCOPE.md`](docs/PROTOTYPE_SCOPE.md)를 보세요.

## M1 이동 테스트

Unity에서 Assets/_Project/Scenes/Movement.unity를 열고 Play를 누릅니다.
세 방을 오가며 발판과 수직 벽, 틈을 시험할 수 있습니다.

- A / D로 이동하고 Space로 점프합니다.
- 공중에서 벽 쪽으로 이동 키를 누르면 매달립니다. W를 함께 누르면 올라갑니다.
- 방향 키를 놓거나 S를 누르면 떨어집니다. R로 현재 방 입구로 돌아갑니다.
- 큰 낙하 충격과 추락은 현재 방 재시작으로 처리합니다.

수집과 동면은 이동 플레이테스트 이후 단계입니다.

## 팀

| 이름 | 역할 |
|---|---|
| 정윤성 | 개발 (코드, 시스템, 빌드) |
| 이승준 | 아트·기획 (아트, 레벨 배치, 연출, 플레이테스트 운영) |

## 기술 스택

- Unity **6000.3.11f1** (URP 2D) — 버전 고정
- Input System, 2D Tilemap, Cinemachine, Test Framework
- Git + Git LFS
- 개발 지침 (규칙은 [`AGENTS.md`](AGENTS.md))

## 시작하기

처음 클론한다면 [`docs/SETUP.md`](docs/SETUP.md)를 순서대로 따라 하세요. 핵심만 요약하면:

```bash
git lfs install
git clone https://github.com/JungYS24/Chain.git
# Unity Hub > Add > 클론한 폴더 (Unity 6000.3.11f1로 열기)
```

## 문서

| 문서 | 내용 |
|---|---|
| [`AGENTS.md`](AGENTS.md) | 코딩 에이전트 규칙, 폴더 구조, 코딩 컨벤션 |
| [`docs/SETUP.md`](docs/SETUP.md) | 개발 환경 세팅, Git LFS, 머지 툴, 협업 규칙 |
| [`docs/PROTOTYPE_SCOPE.md`](docs/PROTOTYPE_SCOPE.md) | 프로토 목표, 포함/제외 범위, 확정 수치, 마일스톤 |
