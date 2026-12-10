# 설정과 실행 방법

이 문서는 이전 `Playground` 씬을 설명합니다. 새 극성탄과 열쇠 규칙은 [PolarityLab 실행 방법](POLARITY_PROGRESS.md)을 참고하세요.

## 권장 Unity 버전

- 권장: Unity 6.3 LTS 계열
- 현재 이 컴퓨터에서 설치한 버전: Unity Hub 3.21.1, Unity Editor 6000.3.23f1 Apple Silicon
- 참고: 2026-09-04 기준 Unity 공식 릴리스 페이지에서 Unity 6.3 LTS가 최신 LTS로 안내됨

`ProjectSettings/ProjectVersion.txt`는 현재 설치된 `6000.3.23f1`에 맞춰 두었다. 실제 설치한 패치 버전이 다르면 Unity가 프로젝트를 열 때 버전 정보를 갱신할 수 있다.

## Unity에서 열기

터미널에서 직접 열고 싶으면 다음을 실행한다.

```bash
open -n "/Applications/Unity/Hub/Editor/6000.3.23f1/Unity.app" --args -projectPath "/Users/youngky/test/maze"
```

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
- 마우스 오른쪽 버튼을 누른 채 드래그: 카메라 회전
- `Left Shift`: 이동 속도 살짝 증가
- `B`: 블랙홀 이동 테스트
- 화면 왼쪽 위 `Forward`, `Left`, `Right`, `Back`: 키보드 입력이 안 잡힐 때 마우스로 이동 테스트
- 화면 왼쪽 위 `Black Hole Move`: 내 캐릭터 블랙홀 이동 테스트


Game 탭을 한 번 클릭한 뒤 키보드를 누른다. Unity는 Game 탭에 포커스가 없으면 키 입력을 게임으로 보내지 않을 수 있다.

이 조작은 첫 로컬 감각 확인용이다. 최종 입력은 명세에 맞춰 아이템, 개발용 패널, 멀티플레이 요청 흐름으로 분리할 예정이다.

## 현재 중요한 제한

- 아직 2인 멀티플레이는 구현하지 않았다.
- 아직 아이템 획득 UI는 없다.
- 아직 실제 Windows 빌드는 만들지 않았다.
- 아직 프로젝트를 에디터에서 열어 패키지 복원, 컴파일, Play 검증은 실행하지 않았다.
