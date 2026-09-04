# 설정과 실행 방법

## 권장 Unity 버전

- 권장: Unity 6.3 LTS 계열
- 현재 이 컴퓨터에서 확인한 상태: Unity Hub와 Unity Editor를 찾지 못함
- 참고: 2026-09-04 기준 Unity 공식 릴리스 페이지에서 Unity 6.3 LTS가 최신 LTS로 안내됨

`ProjectSettings/ProjectVersion.txt`에는 임시로 `6000.3.0f1`을 적어 두었다. 실제 설치한 패치 버전이 다르면 Unity가 프로젝트를 열 때 버전 정보를 갱신할 수 있다.

## Unity에서 열기

1. Unity Hub를 설치한다.
2. Unity 6.3 LTS 계열 에디터를 설치한다.
3. Unity Hub에서 이 폴더(`/Users/youngky/test/maze`)를 프로젝트로 추가한다.
4. 프로젝트를 연 뒤 패키지 복원이 끝날 때까지 기다린다.

웹개발에 비유하면 Unity가 처음 열릴 때 `node_modules`를 다시 만드는 것처럼 `Library/` 폴더를 생성한다. 이 폴더는 Git에 넣지 않는다.

## 프로토타입 씬 만들기

Unity 상단 메뉴에서 다음을 실행한다.

`Tools > Maze Party > Create Prototype Scene`

생성되는 것:

- 평평한 바닥
- 박스 벽으로 만든 작은 미로
- 캡슐 플레이어
- 플레이어 추적 카메라
- 기본 조명
- 시작 위치와 블랙홀 도착 후보 지점

씬은 `Assets/_Project/Scenes/Playground.unity`에 저장된다.

## 조작

- `WASD`: 이동
- `Left Shift`: 이동 속도 살짝 증가
- `L`: 제자리 공중 발사 테스트
- `B`: 블랙홀 이동 테스트

이 조작은 첫 로컬 감각 확인용이다. 최종 입력은 명세에 맞춰 아이템, 개발용 패널, 멀티플레이 요청 흐름으로 분리할 예정이다.

## 현재 중요한 제한

- 아직 2인 멀티플레이는 구현하지 않았다.
- 아직 아이템 획득 UI는 없다.
- 아직 실제 Windows 빌드는 만들지 않았다.
- 현재 환경에는 Unity가 없어 컴파일과 Play 검증을 실행하지 못했다.
