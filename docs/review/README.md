# 캐릭터 검수

저장소에서 [좀비 도감](zombies.html)이나 [플레이어 동작](player.html)을 Chrome으로 연다. 폴더 안의 파일을 함께 두면 인터넷, 서버, Unity 없이 볼 수 있다. 위쪽 탭으로 페이지를 전환한다.

- 좀비 도감에서 카드를 선택하고 대기·보행·공격 자세를 비교한다. 공격을 멈추고 5번째 프레임에서 다른 유형으로 바꾸면 같은 타격 순간을 볼 수 있다. 보행은 비교를 위해 모두 한 주기를 1초로 맞췄다. 수치는 촬영 당시의 기본 설정이다.
- 플레이어 동작은 이동·자세 8개, 전투·피격 7개, 소비품 4개를 포함한다. 이동하는 캐릭터를 따라가며 수평 위치를 고정했다. 점프 높이는 유지한다. 옆 포복은 방향 추적 시점을 사용했고, 소비품은 사용 동작만 재생한다.
- 두 페이지 모두 Unity에서 촬영한 세 방향의 프레임을 반복 재생한다. 오른쪽 위 확대 버튼으로 창을 채우고 Esc로 돌아온다. 진행 막대를 움직이면 해당 프레임에서 멈춘다. 화면의 게임 키 표시는 기본 조작 안내다.

| 검수 키 | 기능 |
| --- | --- |
| ↑ / ↓ | 이전 / 다음 항목 |
| ← / → | 한 프레임씩 이동 |
| Space | 재생 / 일시정지 |
| 1 / 2 / 3 | 앞쪽 / 측면 / 뒤쪽 |

## 촬영본 갱신

게임 코드나 자산을 바꿔도 기존 촬영본은 그대로 유지된다. [촬영 코드](../../Assets/_Game/Editor/CharacterReview.cs)는 에디터에서만 동작한다. 같은 프로젝트를 연 Unity를 닫고 프로젝트 루트에서 다음 PowerShell 명령을 실행한다. Unity 6000.6.12f1과 Python 3.13, Pillow 12.2.0에서 확인했다.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe'
$arguments = @('-batchmode', '-noaudio', '-projectPath', ('"{0}"' -f $PWD.Path),
    '-executeMethod', 'ZombieSurvivor.Editor.CharacterReview.Export',
    '-logFile', ('"{0}\Logs\CharacterReview.log"' -f $PWD.Path))
$job = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) { throw 'Logs/CharacterReview.log 확인 필요' }
python tools/pack_character_review.py
```

Unity가 `Logs/CharacterReview/`에 512×512 원본과 촬영 목록을 기록한다. [패킹 도구](../../tools/pack_character_review.py)가 누락과 가장자리 잘림을 검사한 뒤 [media](media)의 WebP와 설정 목록을 갱신한다. 출력 파일은 같은 이름으로 덮어쓴다. 항목을 추가하면 [목록과 안내](review.js)도 갱신한다. 두 페이지를 새로 열고 구도와 재생을 다시 확인한다.

촬영 중에는 좀비 10종의 보행 자세마다 메시 최저점이 바닥에서 1cm 이내인지 확인한다. 여행자가 엎드리고 일어나거나 포복할 때는 얼굴과 머리·양쪽 어깨의 위치 차이와 바닥 접촉을 확인한다. 일어서기는 검사만 하고 엎드리기 영상에 넣지 않는다. [자세 전환과 손의 움직임](../CHARACTER_PIPELINE.md#엎드리기와-포복)

이 도구로는 이동 거리, 실제 공격 판정, 지형과의 충돌, AI 반응을 검증할 수 없다. 해당 항목은 [게임 검증 기준](../../AGENTS.md#검증-기준)에 따라 플레이 중 확인한다.
