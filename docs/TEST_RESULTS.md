# 테스트 결과

## 2026-09-04

| 항목 | 결과 | 메모 |
|---|---|---|
| 작업 폴더 파일 확인 | 통과 | `MAZE_PARTY_CODEX_SPEC.md`만 존재 |
| Git 저장소 확인 | 부분 통과 | 로컬은 아직 Git 저장소가 아니었음 |
| GitHub 원격 확인 | 통과 | `https://github.com/pandappi/maze.git` 조회 가능, 원격 ref 없음 |
| Unity 설치 확인 | 실패 | `/Applications`에서 Unity Hub와 Unity Editor를 찾지 못함 |
| Unity 프로젝트 열기 | 미실행 | 에디터가 없어 실행 불가 |
| C# 컴파일 | 미실행 | 에디터가 없어 실행 불가 |
| Play 모드 확인 | 미실행 | 에디터가 없어 실행 불가 |

## 다음 테스트

Unity 설치 후 다음 순서로 확인한다.

1. 프로젝트 열기와 패키지 복원
2. `Tools > Maze Party > Create Prototype Scene` 실행
3. `Playground` 씬 Play
4. WASD 이동
5. `L` 제자리 발사
6. `B` 블랙홀 이동
