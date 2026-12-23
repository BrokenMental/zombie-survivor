# 개발 환경

| 항목 | 현재 기준 | 저장소 기준 파일 |
| --- | --- | --- |
| Unity 에디터 | **6000.6.12f1** (`ab2f669eaf9f`) | [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) |
| 언어와 렌더링 | C#, URP 3D 17.6.0 | [manifest.json](../Packages/manifest.json) |
| 입력 | Input System 1.20.1 | [manifest.json](../Packages/manifest.json) |
| 복원할 패키지 | 전이 의존성을 포함한 고정 버전 | [packages-lock.json](../Packages/packages-lock.json) |
| Android 플레이어 | 세로 화면, IL2CPP, 최소 API 25, 대상 API 자동 선택 | [ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset) |

## 클론 후 처음 열기

1. 작업할 브랜치를 체크아웃하고 `ProjectSettings/ProjectVersion.txt`의 `m_EditorVersion`을 확인한다. 브랜치를 바꾼 뒤에도 에디터를 열기 전에 이 값을 다시 확인한다.
2. Unity Hub의 **Installs**에서 같은 버전이 설치되어 있으면 재사용한다. 설치되어 있지 않으면 공식 릴리스 페이지에서 해당 버전만 설치한다. [Unity 6000.6.12f1 다운로드](https://unity.com/releases/editor/whats-new/6000.6.12f1)
3. Unity Hub에서 로그인해 자격에 맞는 라이선스를 활성화한다. **Projects**에 `Assets`, `Packages`, `ProjectSettings`가 있는 저장소 루트를 추가하고 확인한 에디터 버전을 선택한다. 다른 버전으로 변환하라는 안내가 뜨면 취소하고 선택한 에디터와 체크아웃한 브랜치를 확인한다. [Unity Hub 라이선스 관리](https://docs.unity.com/en-us/hub/manage-license)
4. 패키지 복원과 컴파일이 끝나면 Console과 `git status --short`를 확인한다. 처음 열기만 했는데 프로젝트 버전, 패키지 파일, 씬이나 설정에 변경이 생겼다면 커밋 전에 `git diff`로 원인을 확인한다. Unity가 생성하는 `Library`, 캐시, 개인 설정은 Git에서 제외한다.
5. Project 창에서 [`Assets/_Game/Scenes/Arena.unity`](../Assets/_Game/Scenes/Arena.unity)를 연다. Play를 누르면 지진음이 자동으로 시작된다. 검은 화면에 `....?!`가 뜨면 대사창을 클릭하거나 Enter·Space로 넘긴다. WASD/방향키로 이동하며 Shift를 누른 동안 달린다. Ctrl로 점프, X로 구르기, Space로 무기를 교체한다. Q/E 또는 마우스 오른쪽 드래그로 시점을 조절한다. 모바일은 왼쪽 드래그로 이동하고, 이동 중 오른쪽의 달리기 버튼을 누르면 달린다. 오른쪽 빈 공간 드래그로 시점을 조절한다.
6. 도입 중에도 Esc로 설정을 연다. 전투 중에는 상단 설정 또는 Esc를 눌러 일시정지한다. 설정에서 ‘3인칭 · 자유 회전’, ‘3인칭 · 방향 추적’, ‘1인칭’, ‘위에서 보기 · 24도’를 선택한다. ‘계속하기’ 또는 Esc로 돌아오며 카메라 선택은 다시 실행해도 유지된다.

## 게임 음원과 배포

도입 지진음은 지면 진동과 가구·목재 떨림을 섞은 3.8초 녹음 편집본이다. [기존 합성 도구](../tools/build_earthquake.py)는 비교용 파일만 `reviews/Earthquake-synthetic.wav`에 쓴다. 배경음악과 추격 리듬은 실제 파일 기준 80 BPM, 4/4박자 8마디로 맞췄다. 해안의 파도는 별도 22초 반복이다. 인물 신음과 좀비 연기 녹음을 편집해 기존 부위별 피격과 좀비의 위치 음향에 연결했다.

[출처 파일](AUDIO_CREDITS.txt)에 녹음별 제작자, 원본과 라이선스 링크, 변경 내용을 기록했다. Windows 빌드 시 [AudioCredits.cs](../Assets/_Game/Editor/AudioCredits.cs)가 실행 파일 옆에 이 파일을 복사한다. 배포 시 함께 포함한다. 다른 플랫폼은 배포 전에 출처 표시 방법을 별도로 확인한다.

## Windows 음원 시안 검토

2026-12-20에 검토한 Google 웹 시안 제작 경로다. 현재 게임에는 이 서비스의 음원을 사용하지 않았다. 게임 실행 시 Google 로그인이나 네트워크 연결은 필요하지 않다.

- **배경음악**. [Google Flow Music 무료 플랜](https://www.flowmusic.app/pricing)은 [Google 계정 로그인](https://support.google.com/flow/answer/17083868?hl=ko) 후 일일 충전 크레딧으로 곡을 만들고 WAV·MP3·M4A로 내려받을 수 있다. 먼저 WAV로 [다운로드](https://support.google.com/flow/answer/17084348?hl=ko)한다. 현재 Ambient와 Tension은 24초씩 반복되므로 4/4박자 100 BPM 시안은 10마디가 24초다. 실제 길이와 박자를 측정하고 반복 경계를 확인한다.
- **지진 효과음**. Google Flow의 [Mondo Sónico](https://flow.google.com/shared/tool/3bc30441-f559-4ab8-a1b7-6e7046613ad2)는 [배경 소리와 효과음을 따로 내보내는 도구](https://blog.google/innovation-and-ai/models-and-research/google-labs/six-new-tools-built-by-creatives/)다. [기존 도구 사용](https://support.google.com/flow/answer/17104535?hl=ko)은 구독 없이 가능하다. 생성 전 [Flow 크레딧](https://support.google.com/flow/answer/16526234?hl=ko) 잔액과 차감 안내, 필요한 입력을 확인한다. 이 도구의 실제 생성 비용과 출력 형식은 계정에서 확인해야 한다.

첫 시험에서는 별도 승인 없이 결제하거나 비공개 게임 자료를 올리지 않는다. 다음은 효과음 요청 예시다.

> 조용한 실내에서 들리는 4초 길이의 지진. 바닥과 건물 전체가 낮고 거칠게 울리며 빠르게 진동이 커진다. 중간에 불규칙하게 한 번 크게 출렁이고 마지막 0.5초 동안 잦아든다. 가구의 미세한 떨림은 뒤에 작게 남긴다. 노크, 반복 타격, 깨지는 유리, 음악, 사람 목소리는 제외한다.

로컬 파일은 Git에서 제외한 `reviews/`에 보관한다. Windows에서 FFmpeg와 ffprobe가 PATH에 있으면 프로젝트 루트에서 [지진음 검토 도구](../tools/Export-QuakeReview.ps1)로 첫 오디오 트랙 중 원하는 3.8초를 꺼낼 수 있다. 시작 시간은 초 단위이며 기본값은 0이다.

```powershell
.\tools\Export-QuakeReview.ps1 -Source .\reviews\take.wav -StartSeconds 0.1
```

WAV·MP3·M4A·MP4를 받아 44.1kHz, 16비트 스테레오 WAV를 `reviews/quake-<고유번호>.wav`로 만든다. 남은 구간이 짧으면 실패한다. 원본과 게임 파일은 유지한다. 볼륨 조절이나 페이드 처리는 하지 않으므로 양쪽 경계와 반복 타격을 귀로 확인한다. 생성 당시 이용 조건과 [음향 평가 기준](../todo_logs/todo_log_2026-12-20.md#google-flow-무료-사용과-501호-음원-연동-검증)을 확인하기 전에는 검토용으로만 보관한다.

## 야간 식물원 길 찾기 기록

1. Unity에서 [Arena](../Assets/_Game/Scenes/Arena.unity)를 열고 Play를 누른다. 지진부터 전화 종료 전까지 도입 중에 설정을 닫고 에디터 상단의 `Zombie Survivor > Night Walk > 1`을 선택한다.
2. Game 뷰에 초점을 맞춘다. 1번은 서쪽 외곽 상점 앞을 먼저 지나간 뒤 화면 화살표로 구조 부두를 찾는다. 화살표는 처음부터 부두를 가리키며 상점은 따로 표시하지 않는다. 초행자에게는 경로도나 좌표를 보여 주지 않는다.
3. 결과에서 ‘처음부터’를 선택하고 도입 중에 2~4번을 각각 선택한다. 2번은 서쪽, 3~4번은 북쪽의 가까운 외곽 상점을 경유한다. 일반 재시작은 기록용 조건을 해제한다.
4. 프로젝트의 `Logs/NightWalk/walk-번호-시각.csv`를 확인한다. `start`부터 이동 좌표(X/Z), 누적 수평 거리(m), 상점 앞과 부두 중심까지의 수평 거리(m), 손전등 상태를 기록한다. `shop`은 가장 가까운 통행 가능 상점 출입구 바깥 1.6m 지점에서 수평 2m 이내, 높이 차 1m 미만으로 처음 접근했을 때 찍힌다. `Won`은 구조 성공이다. 두 행이 모두 있어야 상점을 경유한 완주로 집계한다.

게임 시각 181초부터 적 생성 없이 시작한다. `seconds`는 그때부터의 게임 시간이며 일시정지 시간은 제외한다. 이동 표본은 0.25초 이상 간격이다. 상점을 지난 뒤 첫 진행 방향과 되돌아간 위치는 X/Z 변화로 확인한다. 거리 증가만으로 길을 잃었다고 판단하지 않는다. 일반 생존 난이도와 전투음은 별도 일반 플레이에서 평가한다.

자동 재검사는 아래 이동 검증 명령에서 메서드를 `ZombieSurvivor.Editor.VerifyBuildingLayout.RunDistrictsAudit`로 바꾸고 `-noaudio`를 추가한다. 해당 프로세스에 `SURVIVOR_NIGHT_ROUTES=1`과 `SURVIVOR_WALK_TRIALS=1`을 함께 지정하면 네 번호를 검사한다. 자동 기록 파일은 `audit-`으로 시작한다.

## Android 빌드용 모듈

에디터에서 Play만 할 때는 Android 모듈 설치를 건너뛴다. APK를 빌드할 때는 Unity Hub의 **Installs**에서 같은 에디터의 **Add modules**를 열고 **Android Build Support**, **Android SDK & NDK Tools**, **OpenJDK**를 추가한다. Unity의 **Preferences > External Tools**에서 해당 에디터에 포함된 SDK·NDK·JDK 경로를 선택한다. [Unity Android 의존성 설치 안내](https://docs.unity3d.com/kr/current/Manual/android-install-dependencies.html)

기존 Android 개발 빌드와 에뮬레이터 검증은 Unity 6000.3.27f2에서 진행했다. [Play-Android.ps1](../tools/Play-Android.ps1)과 [Measure-Android.ps1](../tools/Measure-Android.ps1)을 현재 환경에서 쓸 때는 `-Adb`에 설치한 에디터의 `Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe` 전체 경로를 전달한다.

## 버전 변경

에디터나 패키지를 올리는 작업은 별도 변경으로 진행한다. 전환 후 `ProjectVersion.txt`, `manifest.json`, `packages-lock.json`의 변경을 검토하고 README와 이 문서의 버전, 필요한 빌드 모듈과 검증 결과를 같은 변경에 반영한다.

## 현재 검증 한계

기존 Android 개발 빌드의 에뮬레이터 화면·터치·연속 실행·100마리 측정 조건은 [검증 결과](VALIDATION_20261103.md)를 참고한다. Unity 6000.6.12f1 전환 후에는 Windows 에디터에서 검증했다. 현재 Windows PC판을 우선하며 모바일 검증은 사용자가 명시적으로 요청한 경우에만 진행한다.

실제 기준 기기와 사람의 생존 난이도·타격감 평가는 아직 미정이다.

## 이동 플레이 모드 검증

`ZombieSurvivor.Editor.VerifyMovement.Run`을 `-batchmode -nographics -executeMethod`로 실행한다. 이 검증은 완료 후 직접 종료하므로 `-quit`을 함께 전달하지 않는다. 저장소 루트에서 PowerShell로 실행한다. Hub 설치 경로가 다르면 실행 파일 경로를 해당 설치 위치에 맞춘다.

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe' `
  -batchmode -nographics -projectPath $PWD.Path `
  -executeMethod ZombieSurvivor.Editor.VerifyMovement.Run `
  -logFile (Join-Path $PWD.Path 'unity-movement.log')
```

Unity 6000.6.12f1에서 실제 Input System 키보드 상태 이벤트로 이동·정지, 카메라 추적, 제자리 회전에서 지지 발과 들어 올린 발을 확인했다. 옆걸음 검증은 바닥에 디딘 발의 월드 위치를 연속 프레임에서 비교한다. 비그래픽 모드와 DX11 모드에서 각각 터치·세션·무기·조우·이동 검증이 모두 통과했고 에디터 종료 코드는 0이었다. 검증 과정의 포커스 설정은 배치 검증용으로만 적용한다.

호텔과 3층 건물만 검증하려면 위 실행 명령의 메서드를 `ZombieSurvivor.Editor.VerifyBuildingLayout.Run`으로 바꾼다. 480×854 장면 캡처도 필요하면 `-nographics` 대신 `-force-d3d11`을 사용하고 `SURVIVOR_LAYOUT_CAPTURES` 환경 변수에 캡처 출력 폴더를 지정한다.

Unity 6000.3.27f2의 에디터 검색 인덱스 초기화에서 `UnityEditor.Search.SearchDatabase`의 `ArgumentOutOfRangeException`이 발생했다. 이 특정 에디터 예외는 로그에 남기고 게임 동작 판정에서 제외한다. 다른 Error·Exception·Assert는 실패로 처리한다. 에디터 예외 자체는 해결되지 않았다.

이 검증은 그래픽 화면·터치·Android 기기 성능 확인을 대체하지 않는다.

## 일반 좀비와 피해 처리

Arena에 `EncounterSession`, 플레이어 `Health`, 좀비 프리팹을 연결했다. `NormalEnemy.asset`의 기본 설정은 체력 30, 이동 속도 2, 접촉 피해 10, 접촉 거리 1, 최소 생성 거리 8이다. 생성 간격과 상한은 아래 웨이브 설정으로 분리했다. 플레이어는 체력 100과 피격 후 0.75초 무적 시간을 사용한다. 모두 초기 검증용 수치다.

적은 실제 바닥이 있는 상점 실내와 공원·외곽의 수풀 뒤에서 배회를 시작한다. 플레이어에게 보이거나 카메라 화면 안에서 가려지지 않은 후보는 사용하지 않는다. 위치를 찾지 못하면 다음 생성 주기에 다시 시도한다. 개발 로그의 `spawned`와 `deferred`로 배치와 보류를 확인할 수 있다. 좀비는 발소리·총성의 발생 위치를 조사하며 벽에 가려지면 소리가 닿는 거리가 줄어든다. 사망 집계는 한 번만 수행하며 풀 재사용 시 체력과 청각·배회 상태를 초기화한다.

`PrototypeRenderer`의 전체 화면 패스가 장면 깊이와 플레이어 시야를 읽어 건물 뒤와 먼 곳을 어둡게 표시한다. 시야 밖 좀비의 모델, 체력바와 시야 부채꼴은 숨겨진다.

플레이어 사망 시 이동·추적·생성·타이머가 정지한다. 결과의 Restart 또는 R로 플레이어 체력·위치·무적 시간, 적 활성 상태·처치 수·타이머를 초기화한다. 현재는 아래 자동 사격으로 적을 처치할 수 있다.

기존 `VerifyMovement.Run`에 전투 기초 검증을 추가했다. 화면 밖·최소 거리 생성, 추적, 접촉 피해, 반복 피해 차단·무적 종료 후 피해, 중복 사망 집계 방지, 풀 재사용·체력 복원, 동시 상한, 플레이어 사망 정지와 재시작을 확인했다. 최종 `ENCOUNTER VERIFICATION PASSED`, `MOVEMENT VERIFICATION PASSED`, 종료 코드 0이다. 기존 에디터 검색 예외는 같은 기준으로 별도 기록했다.

## 무기 4종과 자동 사격

`WeaponSettings` 에셋과 `WeaponController`, 풀링되는 `Projectile`을 Arena 플레이어에 연결했다. 캐릭터와 총은 자동 조준한 적에게 함께 돌아간다. 0.08초 간격으로 사거리 안에서 장애물에 가려지지 않은 가장 가까운 적을 찾고, 발사 간격이 끝나면 사격한다. 탄환은 장애물에 맞으면 멈춘다.

에디터 플레이 중 `Encounter`의 `BattleRangeOverlay`에서 **Show Diagnostics**를 켜면 검증용 탄환·탄도·사거리·좀비 시야를 표시한다. 시험 실행기 `VerifyMovement.Run`도 이 옵션을 켜고 검증한다. 기본 플레이에서는 꺼져 있으며 일반 빌드에서는 표시할 수 없다.

| 기본 무기 | 피해/발 | 발사 간격 | 사거리 | 투사체 속도 | 발 수·퍼짐 |
| --- | --- | --- | --- | --- | --- |
| 권총 | 15 | 0.45초 | 21 | 25 | 1발 |
| 산탄총 | 10 | 1초 | 12 | 20 | 5발·40도 |
| SMG | 7 | 0.17초 | 16.5 | 32 | 1발 |
| 소총 | 27 | 0.82초 | 29 | 44 | 1발 |

표의 피해는 사거리 절반까지 적용되는 기본값이다. 이후에는 실제 비행 거리에 따라 감소하며 최대 사거리에서는 기본 피해의 50%를 정수로 반올림한다.

수치는 초기 기본안이며 플레이로 조정한다. 총기별 [탄약과 장비 관리](GAME_DESIGN.md#탄약과-장비-관리)를 적용한다. Space 또는 오른쪽 아래 교체 버튼으로 활성 무기를 전환한다. 활성 무기만 발사하며 무기별 대기시간과 마지막 발사 후 공통 대기시간을 교체 시에도 유지한다. 초기 투사체는 관통 없이 첫 적에게만 피해를 준다. 투사체는 프레임 사이 이동 구간과 적의 충돌 반경을 비교해 빠른 탄환의 통과 누락을 방지하고, 사거리 끝에서 반환한다.

사망 시 발사·투사체 이동이 멈춘다. 처음에는 주먹으로 가까운 적을 자동 공격한다. 거리 상자와 쓰레기통을 F로 열고 드러난 무기를 바라보며 G로 줍는다. 침대와 의자도 같은 버튼으로 사용할 수 있다. 재시작하거나 다음 구역을 시작하면 투사체·조준 대상·공격 대기시간과 무기별 탄약과 내구도가 초기화되고 맨손으로 돌아간다. 기기별 타격감 조정은 후속 작업이다.

`VerifyMovement.Run`에서 기존 피해 검증 중 자동 사격을 격리한 뒤 무기를 별도로 검증한다. 가장 가까운 적 우선, 권총 두 발 처치·비관통, 교체·반복 교체 연사 우회 방지, 산탄 5발과 여러 적 명중, 사거리 밖·적 부재 시 미발사, 이동 중 자동 사격, Space 전환, 사망 시 발사 정지, 재시작 시 무기·투사체 초기화를 확인했다. `WEAPON VERIFICATION PASSED`, 기존 이동·피해 검증도 PASSED, Unity 종료 코드 0이다. 화면·터치 버튼·Android는 아직 미검증이다.

## 시작·웨이브·3분 승패

Arena는 검은 화면에서 지진음으로 시작한다. 소리가 멎은 뒤 검은 화면에서 `....?!` 대사를 넘기면 해안 리조트 501호의 불이 두 번 깜빡인 뒤 켜진다. 지진 중 Enter는 대사까지, 점등 중 Enter는 기상 장면까지 넘긴다. 기상과 기지개는 추가 대사 없이 진행되고 TV가 켜지면 뉴스 대사가 뜬다. 조작법은 이동하는 동안 오른쪽에 표시된다. TV 뉴스와 휴대폰 통화가 끝나면 계단 앞에서 F나 사용 버튼으로 한 층씩 내려간다. 1층 로비에서 처음 거리로 나가면 생존 시간이 흐르기 시작한다. 첫 두 맵을 클리어하면 ‘다음 구역’ 또는 엔터로 진행한다. 식물원에서는 HUD의 방향과 거리를 따라 동쪽 또는 남쪽 해안에 지정된 구조 부두로 이동한다. 출발할 때 접근 가능한 네 후보 중 수평 직선거리가 가장 먼 곳이 선택된다. ‘다시 시작’ 또는 R은 현재 맵을 재시작하고, ‘처음부터’는 첫 맵의 지진 장면으로 돌아간다.

도입 대사와 설정·지도·결과 화면, 전투 버튼은 한글로 표시한다. 이동 도움말에는 Shift·Ctrl·Space를 쓰고 버튼에는 엔터·`esc`·컨트롤·시프트·스페이스바를 쓴다. WASD나 F는 키보드의 글자를 그대로 표시한다. 한글 표시에 [나눔고딕](https://github.com/google/fonts/tree/bd8f81ddb5c74d5c8897b36ad88b440266245103/ofl/nanumgothic)을 사용한다. 배포 조건은 [SIL Open Font License](NANUM_GOTHIC_OFL.txt)에 기록했다.

전투 화면의 ‘설정’ 버튼이나 키보드의 `esc`로 설정을 열 수 있다. 음량 막대를 드래그해 전체 음량을 1% 단위로 조절한다. 같은 줄의 스피커 아이콘을 누르면 음소거가 전환된다. 음소거를 해제하면 선택해 둔 음량으로 돌아오며 두 설정은 게임을 다시 열어도 유지된다. 카메라 드롭다운에서 현재 선택된 모드는 청록색으로 표시한다.

걷기 발소리 4종은 [sturmankin의 콘크리트 위 운동화 걷기 녹음](https://freesound.org/people/sturmankin/sounds/272259/)에서, 달리기 발소리 3종은 [Joseph Sardin의 콘크리트 위 운동화 달리기 녹음](https://bigsoundbank.com/footsteps-shoe-on-concrete-s0514.html)에서 한 걸음씩 잘라 사용한다. 두 녹음은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)이며, 게임용 파일에는 모노 변환과 가장자리 페이드를 적용했다.

`PrototypeWaves.asset`은 시간별 생성 간격·동시 상한·괴물 배정을 관리한다. 각 괴물 에셋은 체력, 체형, 시야, 이동과 접촉 피해를 관리한다. 같은 풀에서 다시 나올 때 해당 유형의 상태를 초기화한다.

| 경과 시간 | 생성 간격 | 동시 상한 | 빠른형 | 브루트 | 앰부셔 | 새 유형 배정 |
| --- | --- | --- | --- | --- | --- | --- |
| 0~60초 미만 | 1.5초 | 30 | 없음 | 매 9번째 | 없음 | 없음 |
| 60~90초 미만 | 0.9초 | 60 | 매 3번째 | 매 9번째 | 매 7번째 | 매 5번째, 웅크린형·추적형 순환 |
| 90~120초 미만 | 0.9초 | 60 | 매 3번째 | 매 9번째 | 매 7번째 | 매 4번째, 난타형·돌진형 추가 |
| 120초 이후 | 0.5초 | 100 | 매 2번째 | 매 7번째 | 매 5번째 | 매 3번째, 장갑형·긴팔형 추가 |

배정은 각 맵에서 성공한 누적 생성 횟수 기준이다. 조건이 겹치면 새 유형, 앰부셔, 브루트, 빠른형 순서로 우선한다. 생성 실패와 상한 도달 시 순서를 소비하지 않는다. 앞 두 맵은 180초 생존 시 승리한다. 식물원에서는 180초가 지난 뒤 부두 앞 표시된 구역에 있어야 구조된다. 체력이 0이면 패배하고 결과에서는 전투가 정지한다. 재시작·타이틀 복귀 시 웨이브·생성 순서·무기·체력·점수·적과 투사체를 초기화한다.

`VerifyMovement.Run`의 플레이 모드 검증에 지진 중 전투 정지·Enter 건너뛰기, 60/120초 전환, 빠른형 배정·속도, 180초 직전 진행·도달 승리, 결과 고정·전투 정지, 승리 후 재시작과 도입 초기화를 추가했다. 경과 시간은 `Advance`에 전달해 경계 규칙을 확인하며 실제 180초 연속 플레이나 성능 시험과는 구분한다. `SESSION/WEAPON/ENCOUNTER/MOVEMENT VERIFICATION PASSED`, 종료 코드 0이다. 기존 에디터 검색 인덱스 예외는 별도 기록했다.
