# 깃털 재테크

활로 새를 잡아서 돈을 모으는 1인칭 사냥 타이쿤 게임입니다. 제한 시간 동안 새를 잡고, 상점에서 팔아 번 골드로 활과 화살을 강화해서 5천억 G짜리 대저택을 사면 엔딩입니다.

강남대학교 게임프로그래밍 기말 프로젝트 (개인) · 강동헌

## 실행 방법

- **빌드:** 제출한 `깃털 재테크` 폴더에서 `깃털 재테크.exe`를 실행합니다 (Windows 64비트). 같은 폴더의 `깃털 재테크_Data` 등이 함께 있어야 합니다.
- **에디터:** Unity 6 (6000.3.10f1, URP)로 이 폴더를 열고 `Assets/Scenes/Title.unity`에서 재생합니다. 빌드 순서는 Title → Shop → Hunt입니다.
- 따로 준비할 에셋은 없습니다. 필요한 모델, 폰트, 소리는 모두 저장소에 들어 있습니다.

## 조작

| 입력 | 동작 |
|---|---|
| 마우스 이동 | 시점 돌리기 (조준점은 화면 가운데) |
| 왼쪽 버튼 누르고 있기 | 시위 당기기. 끝까지 당겨야 발사, 다 당기면 '딱' 소리 |
| '딱' 직후에 떼기 | PERFECT: 치명타 확률 상승, 화살 속도 증가 |
| SPACE / Q | 속사 스킬 (강화로 해금) |
| ESC | 일시정지, 설정(음량, 마우스 감도) |

## 게임 흐름

타이틀 → 사냥(기본 30초) → 상점에서 정산 → 강화 → 다시 사냥. 사냥터는 입구 숲, 안개 숲, 설산, 용암 지대 네 곳입니다.

## 주요 코드

| 파일 | 내용 |
|---|---|
| `Assets/Scripts/BowController.cs` | 활 당기기, PERFECT, 조준 흔들림, 마우스 시점 |
| `Assets/Scripts/HuntManager.cs` | 사냥 진행, HUD, 처치 처리, 사냥터 배경 |
| `Assets/Scripts/GameData.cs` | 조정 값, 강화, 저장 |
| `Assets/Scripts/ShopManager.cs` | 상점, 정산, 강화 화면 |
| `Assets/Scripts/TitleManager.cs` | 타이틀 화면 |

화면 구성은 대부분 코드에서 만듭니다.

## AI 활용

Claude(Anthropic)를 MCP for Unity로 Unity 에디터에 연결해 사용했습니다. 게임 코드는 대부분 Claude가 작성했고, 기획·밸런스 결정·플레이 테스트는 직접 했습니다. 자세한 내용은 최종 보고서에 적었습니다.

## 외부 에셋

| 자료 | 출처 · 라이선스 | 위치 |
|---|---|---|
| Kenney Nature Kit | kenney.nl, CC0 | `Assets/Resources/Nature` |
| Kenney Interface Sounds, RPG Audio | kenney.nl, CC0 | `Assets/Resources/Sounds` |
| Juhani Junkala 음악 | OpenGameArt, CC0 | `Assets/Resources/Sounds/bgm_*` |
| Galmuri 폰트 | quiple/galmuri, SIL OFL 1.1 | `Assets/Resources/Fonts` |
| Pretendard 폰트 (현재 미사용) | orioncactus/pretendard, SIL OFL 1.1 | `Assets/Resources/Fonts` |

그 밖의 효과음은 Claude가 파이썬으로 합성했습니다. 라이선스 파일은 `Assets/ThirdParty`와 `Assets/Resources/Fonts`에 있습니다.
