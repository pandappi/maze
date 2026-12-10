# 테스트 결과

## 2026-09-04

| 항목 | 결과 | 메모 |
|---|---|---|
| 작업 폴더 파일 확인 | 통과 | `MAZE_PARTY_CODEX_SPEC.md`만 존재 |
| Git 저장소 확인 | 부분 통과 | 로컬은 아직 Git 저장소가 아니었음 |
| GitHub 원격 확인 | 통과 | `https://github.com/pandappi/maze.git` 조회 가능, 원격 ref 없음 |
| Unity Hub 설치 | 통과 | Unity Hub 3.21.1 설치 및 CLI 실행 확인 |
| Unity Editor 설치 | 통과 | Unity Editor 6000.3.23f1 Apple Silicon 설치 |
| Unity 프로젝트 열기 | 실패 | 라이선스 미활성화로 `No valid Unity Editor license found` 발생 |
| Unity Hub 프로젝트 인식 | 수정 중 | `No project found` 대응으로 기본 ProjectSettings 파일 추가 |
| C# 컴파일 | 미실행 | 프로젝트 첫 열기 후 확인 |
| Play 모드 확인 | 미실행 | 프로젝트 첫 열기 후 확인 |
| 키보드 입력 | 수정 중 | Legacy 입력 대신 Unity 6 Input System 직접 사용으로 변경, 마우스 이동 버튼 추가 |
| Game 탭 테스트 화면 | 수정 중 | 시작 카메라가 외곽 벽에 막히는 문제 대응 |
| 핑크색 벽 | 수정 중 | 테스트 재질을 URP Lit 대신 Standard 셰이더로 변경 |
| 카메라 회전 | 미실행 | 마우스 오른쪽 드래그 회전 추가 후 에디터 검증 필요 |
| 카메라 벽 가림 방지 | 미실행 | SphereCast 기반 보정 추가 후 에디터 검증 필요 |
| 자유낙하 | 미실행 | 발사와 블랙홀 출구 낙하를 중력 기반으로 변경 후 검증 필요 |
| 더미 상대 발사 | 미실행 | `Launch Dummy` 버튼 추가 후 에디터 검증 필요 |
| 공중 상대 방향 표시 | 미실행 | 더미가 공중에 뜰 때 빨간 화살표 표시 추가 후 검증 필요 |
| 공중 허우적 회전 | 미실행 | 머리부터 넘어가는 방향의 몸통 회전과 팔/다리 흔들림 검증 필요 |
| 임시 캐릭터 외형 | 미실행 | 원기둥 몸통, 둥근 윗부분, 긴 다리, 앞쪽 LCD 얼굴판이 잘 보이는지 검증 필요 |
| 뒤따라가기 카메라 | 미실행 | 낮은 3인칭 카메라, 하늘 올려다보기, 위에서 내려다보기 제한 검증 필요 |
| 블랙홀 하강 모션 | 미실행 | 블랙홀 진입 시 몸은 똑바로 내려가고 양팔이 위로 파닥이는지 검증 필요 |

## 다음 테스트

Unity 설치 후 다음 순서로 확인한다.

1. 프로젝트 열기와 패키지 복원
2. `Tools > Maze Party > Create Prototype Scene` 실행
3. `Playground` 씬 Play
4. WASD 이동
5. `B` 블랙홀 이동
