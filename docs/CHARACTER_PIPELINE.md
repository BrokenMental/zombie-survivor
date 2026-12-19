# 3D 캐릭터 파이프라인 (Unity Humanoid 표준)

코드 기반 프로토타입 모델(`ArenaModels.cs`) 대신 외부 3D 캐릭터(`.fbx` / `.glb`)를 바로 교체·연동하기 위한 표준 규격입니다.

현재 여행자는 `TravelerRig`가 움직이는 본체에 Blender로 만든 머리카락·배낭·신발을 결합합니다. 얼굴 표면에 코와 볼, 입술의 굴곡을 주고 평소 손과 휴대폰을 쥔 손의 손가락을 같은 순서로 구성합니다. 재킷과 소매에는 직물 재질을 적용합니다. 501호의 가구와 바닥은 나무·직물·금속 질감의 자체 제작 텍스처를 공유합니다.

## 좀비 10종 모델 비교

Unity 6000.6.12f1에서 같은 카메라로 촬영한 480×854 화면입니다. 각 이미지를 열어 얼굴과 옷의 경계를 확인할 수 있습니다.

| 유형과 구분점 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 일반형 · 옆으로 넘긴 머리와 가슴 주머니 | [![일반형 변경 전](undead/walker-before.png)](undead/walker-before.png) | [![일반형 변경 후](undead/walker-after.png)](undead/walker-after.png) |
| 빠른형 · 좁은 허리와 사선 무늬 | [![빠른형 변경 전](undead/runner-before.png)](undead/runner-before.png) | [![빠른형 변경 후](undead/runner-after.png)](undead/runner-after.png) |
| 브루트 · 넓은 어깨와 앞치마 | [![브루트 변경 전](undead/brute-before.png)](undead/brute-before.png) | [![브루트 변경 후](undead/brute-after.png)](undead/brute-after.png) |
| 앰부셔 · 검은 후드와 비대칭 옷자락 | [![앰부셔 변경 전](undead/ambusher-before.png)](undead/ambusher-before.png) | [![앰부셔 변경 후](undead/ambusher-after.png)](undead/ambusher-after.png) |
| 웅크린형 · 솟은 등과 멜빵 | [![웅크린형 변경 전](undead/croucher-before.png)](undead/croucher-before.png) | [![웅크린형 변경 후](undead/croucher-after.png)](undead/croucher-after.png) |
| 추적형 · 목을 감싸는 후드와 긴 외투 | [![추적형 변경 전](undead/tracker-before.png)](undead/tracker-before.png) | [![추적형 변경 후](undead/tracker-after.png)](undead/tracker-after.png) |
| 난타형 · 머리띠와 허리띠 | [![난타형 변경 전](undead/brawler-before.png)](undead/brawler-before.png) | [![난타형 변경 후](undead/brawler-after.png)](undead/brawler-after.png) |
| 돌진형 · 안전모와 작업복 띠 | [![돌진형 변경 전](undead/charger-before.png)](undead/charger-before.png) | [![돌진형 변경 후](undead/charger-after.png)](undead/charger-after.png) |
| 장갑형 · 둥근 견갑과 가슴판 | [![장갑형 변경 전](undead/armored-before.png)](undead/armored-before.png) | [![장갑형 변경 후](undead/armored-after.png)](undead/armored-after.png) |
| 긴팔형 · 가느다란 몸통과 사선 띠 | [![긴팔형 변경 전](undead/lunger-before.png)](undead/lunger-before.png) | [![긴팔형 변경 후](undead/lunger-after.png)](undead/lunger-after.png) |

[의상 제작 스크립트](../tools/build_undead.py)는 [여행자 스크립트](../tools/build_traveler.py)의 곡면 생성 함수와 Blender 내장 FBX 내보내기 플러그인을 공유합니다. 의상을 수정할 때 프로젝트 루트에서 실행합니다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --factory-startup --offline-mode -noaudio --python-exit-code 1 --python tools/build_undead.py
```

[UndeadOutfits.fbx](../Assets/_Game/Resources/UndeadOutfits.fbx)의 메시 이름은 `EnemyKind`와 일치해야 합니다. 기존 메타 파일과 읽기 권한을 유지합니다. `ArenaModels`가 팔레트 UV와 정점을 읽고 골반에서 가슴까지 회전량을 점차 늘려 몸통을 구부립니다. `VerifyBuildingLayout.RunFacesAndLighting`으로 의상 열 벌의 이름과 크기, 자세별 메시, 정면·후면과 야간 공격 준비 화면을 확인합니다.

## 야간 군중 비교

팔꿈치 위의 접힌 소매 끝이 팔 전체를 감싸므로 옆이나 뒤에서도 팔의 방향을 볼 수 있습니다. 야간 조명 아래에서 열 유형을 모아 보행과 공격 준비 자세를 비교했습니다. 이 검사는 렌더러를 직접 켜고 정해진 위치에 배치합니다. 실제 추적 중 시야와 가림 처리는 별도로 확인합니다.

| 보행 | 공격 준비 |
| --- | --- |
| ![야간 보행](undead/night-walk.png) | ![야간 공격 준비](undead/night-windup.png) |

## 야간 추적 중 카메라 회전

| 뒷줄에서 출발한 추적형의 공격 준비 | 밀집한 상태에서 본 외투 |
| --- | --- |
| ![추적형 공격 준비](undead/rear-windup.png) | ![회전 중 외투](undead/chase-side.png) |

`RunFacesAndLighting`은 정지 자세 비교를 마치면 세션을 재시작합니다. 돌진형과 긴 외투 세 유형을 배치하고 실제 추적과 공격을 진행하며 3초 동안 카메라를 한 바퀴 돌립니다. 시작 위치가 뒤였던 적이 공격을 준비하면 해당 장면을 따로 저장합니다. 여러 몸이 겹치면 공격하는 팔이 가려집니다. 공격 준비 상태의 검출만으로 플레이어가 공격을 예측했다고 판단할 수 없습니다.

## 여행자 모델 비교

Windows Unity 6000.6.12f1에서 같은 위치와 카메라 구도로 촬영한 480×854 화면입니다. 각 이미지를 열면 원본 크기로 볼 수 있습니다.

| 구도 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 얼굴과 옷깃 | [![기존 얼굴](traveler/portrait-before.png)](traveler/portrait-before.png) | [![새 얼굴](traveler/portrait-after.png)](traveler/portrait-after.png) |
| 배낭과 뒷머리 | [![기존 배낭](traveler/pack-before.png)](traveler/pack-before.png) | [![새 배낭](traveler/pack-after.png)](traveler/pack-after.png) |
| 전신과 신발 | [![기존 전신](traveler/profile-before.png)](traveler/profile-before.png) | [![새 전신](traveler/profile-after.png)](traveler/profile-after.png) |

## 여행자 부분 모델 재생성

원본은 [Blender Python 스크립트](../tools/build_traveler.py)입니다. Blender 5.3.0의 내장 FBX 내보내기 플러그인으로 [TravelerDetails.fbx](../Assets/_Game/Resources/TravelerDetails.fbx)를 만듭니다. 이미 내보낸 파일이 Git에 있으므로 Unity에서 플레이할 때 Blender를 실행할 필요가 없습니다. 모델을 바꿀 때만 프로젝트 루트에서 다음 명령으로 재생성합니다.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --factory-startup --offline-mode -noaudio --python-exit-code 1 --python tools/build_traveler.py
```

- 기존 FBX를 덮어쓰므로 스크립트에서 원본을 수정하고 `.meta`와 GUID를 유지합니다. 입력 단위는 mm입니다. 내보낼 때 m로 변환하고 Unity에서 Y축이 위, Z축이 앞이 되도록 맞춥니다.
- `Waves`와 `Daypack`은 몸통 좌표를 사용합니다. `Hiker`는 신발 중심 기준으로 만들어 양발에 배치합니다. 첫 가방을 주우면 배낭·어깨끈·물병을 함께 표시합니다. 침대에 누울 때는 착용한 배낭을 숨기고 신발을 벗습니다.
- Unity 임포트에서 Read/Write를 유지합니다. [ArenaModels.cs](../Assets/_Game/Scripts/ArenaModels.cs)가 세 메시의 정점·법선·UV·삼각형을 한 번 읽어 저장하고 자세별 본체에 결합합니다. [기존 원단 텍스처](../Assets/_Game/Resources/TravelerFabrics.png)의 색상 칸을 공유합니다. 부분 메시에는 별도 Animator가 필요 없습니다.
- [VerifyBuildingLayout](../Assets/_Game/Editor/VerifyBuildingLayout.cs)의 `RunMotionAudit`에서 메시 이름·크기·중심·법선·UV와 동작을 확인합니다. `SURVIVOR_LAYOUT_CAPTURES`에 저장 폴더를 지정하면 정지와 달리기의 얼굴·등·전신을 같은 구도로 비교할 수 있습니다. `RunIntroPhone`에서 접촉과 표정을, `RunArrivalAudit`에서 같은 모델을 쓰는 거리 생존자를 확인합니다.

첫 거리 조우에 나오는 생존자의 손은 손목에서 손바닥으로 이어지고 엄지와 굽은 손가락을 따로 모델링했습니다. 좀비는 가늘어진 손목과 길고 오므린 손가락을 사용합니다. 움푹 팬 눈과 광대, 동공 없는 눈과 불규칙한 치열로 좀비 얼굴을 구분하고 각 유형의 가면·후드·헬멧을 유지합니다.

## 가방 획득 전후의 여행자

`SurvivorInventory`에 든 가방 수로 착용 여부와 수납칸을 결정합니다. `ArenaModels.TravelerPoses`는 배낭이 없는 몸통과 착용한 몸통의 자세를 따로 보관합니다. 배낭 유무에 따라 다리 정점이 시작하는 위치가 달라져서 `TravelerRig`도 해당 몸통의 다리 범위를 사용합니다. 거리에서 만나는 다른 생존자는 자체 배낭을 유지합니다.

`RunMotionAudit`에서 두 가방을 G로 줍고, 보이는 메시와 수납칸을 각각 검사합니다. [착용 전후와 구역 이동 검증](../todo_logs/todo_log_2026-12-20.md#가방-획득과-여행자-착용-연동)

## 회전과 달리기 및 구르기

| 구르기 수정 전 | 구르기 수정 후 |
| --- | --- |
| ![분리된 얼굴 표면](traveler/roll-before.png) | ![머리를 따라가는 얼굴](traveler/roll-after.png) |

| 방향 전환 | 달리기 |
| --- | --- |
| ![앞머리와 이마](traveler/turn-detail.png) | ![배낭과 지지 발](traveler/sprint-detail.png) |

구르기에서는 `TravelerRig.RollHead`가 머리와 표정 표면의 공통 회전과 위치를 계산합니다. 목에서만 회전량을 점차 늘리고 턱 위의 정점에는 같은 변환을 적용합니다. 빈 오른손도 발 쪽으로 늘어지지 않도록 가슴 앞으로 당깁니다.

발목을 돌릴 때는 [신발 원본](../tools/build_traveler.py)의 밑창 바닥과 경사진 가장자리 중 더 낮은 점을 기준으로 높이를 맞춥니다. 신발의 크기나 원점을 바꾸면 `TravelerRig.Advance`의 치수도 다시 확인합니다. 지지 발까지 다리가 닿지 않으면 골반을 최대 9cm 내립니다. 공중에 뜨는 달리기 구간은 지지 발 검사에서 제외합니다.

`RunMotionAudit`은 달리기·방향 전환·구르기·일어나기 중 머리와 표정 표면의 상대 위치, 손과 소매의 배낭 내부 진입, 신발과 바닥 사이 거리를 검사합니다. 바닥 기준은 평지의 플레이어 중심 아래 1m입니다. 배낭은 안쪽 직육면체로 근사하며 끈과 물병은 별도로 화면에서 살펴봅니다.

## 501호에서 이불을 걷고 신발 신기

| 이불 걷기 | 침대 끝에 앉기 | 오른발 신기 | 왼발 신기 |
| --- | --- | --- | --- |
| [![이불 끝을 미는 양손](traveler/grip-175.png)](traveler/grip-175.png) | [![침대 끝에서 발을 내린 자세](traveler/seat-340.png)](traveler/seat-340.png) | [![오른발을 넣는 모습](traveler/right-454.png)](traveler/right-454.png) | [![왼발을 넣는 모습](traveler/left-535.png)](traveler/left-535.png) |

지진이 멎은 뒤 검은 화면에서 `....?!` 대사를 넘기면 객실 조명이 두 번 깜빡이며 켜집니다. 완전히 밝아지고 0.55초 뒤 눈을 뜹니다. [WakeUpRig](../Assets/_Game/Scripts/ArenaModels.WakeUp.cs)가 6.25초 동안 상체, 양손, 무릎과 발목을 움직입니다. 이불은 발치 쪽을 고정하고 손이 미는 동안 윗단을 들어 올린 뒤 접힌 모양으로 가라앉힙니다. 신발은 침대 옆 바닥에 고정해 두고 발이 들어간 뒤 발걸음을 따라 움직입니다. 일반 휴식에서 일어날 때는 기존 0.64초 동작을 유지합니다.

침대 끝에 앉은 채로는 바닥까지 다리가 닿지 않습니다. 골반을 가장자리 밖으로 옮겨 몸을 낮추고, 고정된 허벅지와 종아리 길이에 맞춰 무릎을 굽힙니다. 신발을 신는 동안에는 지지하는 발 쪽으로 무게를 옮기고 시선을 발끝에 둡니다. 손목은 이불 윗단의 두 지점을 따라가고 양옆 천은 조금 늦게 움직입니다.

`VerifyBuildingLayout.RunIntroPhone`은 도입부의 양다리 길이, 발목 이동, 바닥 접지, 양말 위 이불 높이, 손과 이불 사이 거리, 건너뛰기와 재시작을 검사합니다. 위 이미지는 얼굴과 카메라의 `LateUpdate`가 끝난 뒤 촬영한 960×540 카메라 화면입니다. 대사창은 포함하지 않습니다.

[이전 이불](traveler/wake-125.png) · [이전 회전](traveler/wake-260.png) · [이전 신발 착용](traveler/wake-482.png) · [이전 기립](traveler/wake-612.png)

## 침대에서 일어난 뒤 하품과 기지개

| 기존 하품 | 수정한 하품 | 기지개 |
| --- | --- | --- |
| ![기존 측면](traveler/yawn-before.png) | ![수정한 측면](traveler/yawn-after.png) | ![도입 카메라](traveler/stretch.png) |

하품할 때 손목이 가슴 앞을 돌아가고 오른쪽 팔꿈치가 아래를 향합니다. 팔을 들어 올리며 하품용 팔꿈치 방향의 영향을 줄입니다. 양팔을 내릴 때도 몸 옆으로 원호를 그립니다. 첫 장면에만 시야각 55°를 적용합니다.

`RunIntroPhone`은 하품 시작부터 3.25초 동안 소매와 손 정점이 몸통 안쪽에 들어가거나 480×854 화면 좌우를 벗어나는지 확인합니다. 재킷과 연결되는 어깨 두 단면은 관통 검사에서 제외합니다. 몸통은 높이에 따라 폭과 깊이가 달라지는 타원으로 근사하므로 실제 옷 표면은 측면 캡처로도 확인합니다.

<a id="첫-대사를-넘겨-tv-켜기"></a>

## 기지개를 마치고 TV 켜기

| 기존 전환 12프레임 | 수정 후 12프레임 | 수정 후 25프레임 |
| --- | --- | --- |
| ![기존 전환](traveler/tv-before.png) | ![팔을 내리는 중](traveler/tv-after.png) | ![TV 쪽으로 손을 뻗은 모습](traveler/tv-switch.png) |

기지개를 시작한 지 3.35초가 지나면 자동으로 TV에 손을 뻗습니다. 하품이나 기지개 도중 Enter 또는 Space를 누르면 그 순간의 양손 위치와 오른쪽 팔꿈치 방향에서 TV 동작을 시작합니다. 오른손이 TV 쪽으로 뻗는 0.40초에 전원을 켜고, 왼팔은 들어 올렸던 높이에 맞춰 몸 옆으로 내립니다. 화면은 기상 구도에서 뉴스 화면으로 이동합니다. `RunIntroPhone`은 하품과 기지개에서 각각 Enter를 눌러 손목의 프레임 간 이동 거리, 몸통 관통, 전원 상태를 검사합니다.

## 3D 외형·동작 작업 기준

1. 주인공, 근접 소품, 주요 실내 가구에 모서리와 관절 윤곽이 부드러운 메시를 사용하고, 나무·천·금속의 차이가 조명에서도 읽히도록 재질을 입힌다. 현재의 501호 가구와 여행자 외형을 작업 기준으로 삼는다.
2. 새 모델을 제작하거나 도입할 때는 Blender 제작 또는 사용 조건이 확인된 외부 자산을 우선 검토한다. 기존 여행자 메시를 다듬는 작업은 현재 리그와 손·머리 소켓을 기준으로 진행한다. 단순 도형은 임시 배치나 충돌 검증에 사용한다.
3. 외형을 교체할 때 충돌과 조작 위치, 휴대폰·무기 접점과 애니메이션 연결을 함께 확인한다. 인트로 클로즈업과 세로 화면에서 손이 물건을 쥐는 위치, 발이 바닥에 닿는 순간, 몸·옷·가구의 겹침, 자세가 이어지는 동작을 실제 플레이로 확인한다.
4. 인물과 소품이 함께 움직일 때는 손과 물체가 닿는 구간, 무게를 받는 발, 관절 길이를 연속 프레임에서 확인한다. 팔다리 길이는 기본 자세를 기준으로 유지한다. 손발이 목표에 닿지 않으면 몸의 위치, 디딤 순서나 소품 배치를 먼저 조정한다.

## 여행자 모델링 평가 기준

Windows PC의 카툰풍 3D 게임에서 보이는 여행자에 대해 아래 8개 부문과 40개 항목을 확정한 평가표로 사용한다. [콘텐츠 평가와 사용 조건](../AGENTS.md#콘텐츠-평가와-사용-조건)에 따라 800점 만점의 합계를 8로 나눈다. **총점 640점 초과**일 때만 점수 기준을 통과한다. 정확히 640점이면 평균 80점으로 사용을 보류한다. 반올림 전에 판정한다. 수치는 화면을 검토한 사람의 판단이며 자동 검사 결과는 별도로 기록한다.

각 행의 다섯 항목을 각각 20점 만점으로 채점한다. 0점은 누락, 5점은 형태가 깨짐, 10점은 알아볼 수 있지만 평소 구도에서도 결함이 두드러짐, 15점은 기본 구도에서 자연스럽지만 확대하거나 움직이면 단점이 보임, 18점은 여러 구도에서 설득력이 있고 작은 흠이 남음, 20점은 검사한 구도에서 지적할 결함이 없음이다. 중간 점수는 인접한 두 수준의 특징이 함께 보일 때 쓴다.

| 부문 | ① | ② | ③ | ④ | ⑤ |
| --- | --- | --- | --- | --- | --- |
| 얼굴 | 턱·볼 윤곽 | 눈과 시선 | 코·입 형태 | 피부 음영 | 표정 구분 |
| 머리카락 | 전체 윤곽 | 가르마와 앞머리 | 옆머리·뒷머리 | 결·색 변화 | 두피·귀 경계 |
| 전신 비율 | 정수리·턱과 등신 | 샅높이와 허리높이 | 어깨·팔길이와 손끝 | 허벅지·종아리와 발 | 전신 실루엣과 자세별 일관성 |
| 몸체 | 가슴·등 입체감 | 목·어깨 연결 | 팔꿈치 곡선 | 허리·골반 연결 | 무릎·발목 윤곽 |
| 손 | 손바닥 비율 | 손가락 길이·굽힘 | 엄지 분리 | 손목 연결 | 이불·전화·무기 접점 |
| 의상 | 재킷 실루엣 | 깃·여밈 | 소매 주름 | 바지 주름 | 재질과 마감 |
| 신발·배낭 | 신발 구조 | 끈·밑창 | 배낭 형태 | 끈·버클·수납 | 착용 위치 |
| 동작 | 기상·접지 | 하품·기지개 | TV·통화 전환 | 달리기·회전 | 구르기·공격 |

전신은 머리카락과 신발 바닥 두께를 제외한 키를 기준으로 비교한다. [제8차 사이즈코리아 자료 분석 표 2](https://www.jesk.or.kr/archive/detail/494?is_paper=y)의 한국 성인 남성 2,499명 평균 치수에서 키 1,726.8mm에 대한 샅높이 772.0mm(44.7%), 허리높이 1,046.0mm(60.6%), 팔길이 578.9mm(33.5%)의 비율을 구했다. 게임에서 키 자체는 유지하고 이 세 비율을 목표로 삼는다. 옷과 신발을 착용한 모델의 추정 기준점과 오차, 정면과 측면 전신, 걷기·달리기·앉기 화면을 함께 확인한다. 등신·세부 관절·장비 크기는 별도로 화면에서 평가한다.

3인칭에서는 501호 침대 옆 가방을 줍기 전 같은 자리에서 여행자가 카메라와 같은 방향을 향할 때 자유 회전과 방향 추적 화면을 비교한다. 깃 위부터 재킷 밑단까지와 허리띠 아래부터 신발 위까지의 화면상 길이를 잰다. 이 구도에서 상의와 바지는 약 1:1.4를 목표로 한다. 카메라 각도, 동작과 옷차림에 따라 달라지는 연출 기준이다. `RunMotionAudit`은 카메라에 투영한 기준점의 비율 1:1.30~1.60과 하단 여백 12% 이상을 확인한다. 의복 실루엣과 버튼 가림은 별도로 [Windows 화면](../todo_logs/todo_log_2026-12-20.md#3인칭-의상-비율과-카메라-구도)에서 확인한다.

수정 전후에 같은 PC 카메라와 동작 시점을 비교한다. 501호 정면·측면, 신발 착용, 기지개, 통화, 실외 전신과 배낭을 확인한다. 대표 화면과 항목별 감점 사유를 남긴다. 확인하지 못한 부문은 임의로 채점하거나 평균에서 빼지 않는다. 새 관통이나 접점 이탈, 동작 검사 실패가 있으면 원인을 해결한 후 다시 평가한다.

### 2026년 12월 20일 평가와 비교 화면

이전 점수는 7개 부문에 대한 첫인상으로 평균 62.86점이었다. 당시에는 세부 항목을 채점하지 않았다. 아래 표는 전신 비율을 독립시키기 전 7개 부문 평가다. 당시 몸체 ①은 상하체 비율이었다. 같은 카메라에서 개선된 곳과 감점한 이유를 함께 적었다.

| 부문 | 이전 인상 | ① | ② | ③ | ④ | ⑤ | 최종 | 관찰과 감점 이유 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 얼굴 | 55 | 16 | 17 | 16 | 16 | 17 | 82 | 눈꺼풀과 홍채가 맞물리고 코 밑의 얼룩이 줄었다. 턱 아래에 경계가 남고 시선과 입 모양의 변화가 제한적이다. |
| 머리카락 | 65 | 17 | 17 | 16 | 15 | 16 | 81 | 앞머리 방향과 길이에 차이가 생겼다. 역광에서는 뒷머리 결이 뭉치며 귀 앞 경계가 날카롭다. |
| 몸체 | 65 | 16 | 15 | 16 | 15 | 16 | 78 | 팔꿈치가 둥글게 접히고 목과 턱이 구분된다. 정면 어깨선과 골반이 꺾이는 옆모습은 아직 각지다. |
| 손 | 45 | 16 | 16 | 16 | 16 | 15 | 79 | 엄지가 분리되고 전화기를 들 때 손목이 보인다. 하품 때 입과 손이 살짝 떨어지고 무기를 쥘 때 손가락별 접촉은 근사한다. |
| 의상 | 65 | 16 | 17 | 16 | 15 | 16 | 80 | 깃과 가슴 주머니, 지퍼와 소맷단이 읽힌다. 어깨 봉제선은 확대하면 거칠고 바지 주름이 일정하다. |
| 신발·배낭 | 75 | 17 | 17 | 18 | 18 | 17 | 87 | 끈과 밑창, 수납부와 고정 끈이 여러 거리에서 구분된다. 앞코 경계와 물병 고정띠는 단순하다. |
| 동작 | 70 | 18 | 17 | 17 | 17 | 17 | 86 | 이불과 발 접지, 소매가 접히는 과정과 통화 전환이 안정적이다. 달릴 때 손이 다소 펴져 있고 구르기에서 팔과 바닥 사이 여유가 작다. |

**합계 573/700, 평균 81.86점**으로 목표를 넘었다. 몸체와 손은 개별 80점에 못 미친다. [검사 조건과 수치](../todo_logs/todo_log_2026-12-20.md#여행자-모델링-평가와-네-차례-수정)를 함께 본다.

| 수정 전 | 수정 후 |
| --- | --- |
| ![501호 정면 수정 전](traveler/review-1220/face-before.png) | ![501호 정면 수정 후](traveler/review-1220/face-after.png) |
| ![휴대폰을 꺼내는 손 수정 전](traveler/review-1220/lift-before.png) | ![휴대폰을 꺼내는 손 수정 후](traveler/review-1220/lift-after.png) |
| ![통화 수정 전](traveler/review-1220/call-before.png) | ![통화 수정 후](traveler/review-1220/call-after.png) |
| ![거리 얼굴과 재킷 수정 전](traveler/review-1220/traveler-portrait-before.png) | ![거리 얼굴과 재킷 수정 후](traveler/review-1220/traveler-portrait-after.png) |
| ![측면 전신 수정 전](traveler/review-1220/traveler-profile-before.png) | ![측면 전신 수정 후](traveler/review-1220/traveler-profile-after.png) |
| ![배낭과 뒷머리 수정 전](traveler/review-1220/traveler-pack-before.png) | ![배낭과 뒷머리 수정 후](traveler/review-1220/traveler-pack-after.png) |
| ![달리기 수정 전](traveler/review-1220/detail-sprint-18-before.png) | ![달리기 수정 후](traveler/review-1220/detail-sprint-18-after.png) |

최종 동작의 접점은 [신발 착용](traveler/review-1220/wake-454.png), [하품 측면](traveler/review-1220/stretch-75-side.png), [통화 근접](traveler/review-1220/phone-4-ear.png)에서 확인할 수 있다. 501호는 Windows 1280×720 게임 창에서 같은 연출 시점에 촬영했다. 실제 프레임은 조금씩 다를 수 있다. 실외는 Unity의 동일한 검사 카메라를 사용했다.

### 전신 비율 보정 후 평가

[같은 시점의 보정 전](traveler/review-1220/traveler-profile-after.png) · [보정 후](traveler/review-1220/proportion-profile.png) · [검사와 측정 조건](../todo_logs/todo_log_2026-12-20.md#여행자-전신-비율-기준과-체형-보정)

| 정면 | 측면 |
| --- | --- |
| ![여행자 정면](traveler/review-1220/proportion-front.png) | ![여행자 측면](traveler/review-1220/proportion-side.png) |

키 대비 샅높이는 33.8%에서 44.7%, 허리높이는 52.2%에서 60.6%, 팔길이는 38.2%에서 33.5%로 바뀌었다. 팔길이는 어깨부터 손목까지의 리그 기준 길이다. 손이 물체에 닿는 동작에서는 손목 목표에 따라 달라질 수 있다.

| 부문 | ① | ② | ③ | ④ | ⑤ | 합계 | 관찰과 감점 근거 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 얼굴 | 16 | 17 | 16 | 16 | 17 | 82 | 축소 후에도 눈꺼풀과 표정은 보인다. 턱 아래 경계와 고정된 시선, 작은 입 변화가 남는다. |
| 머리카락 | 17 | 17 | 16 | 15 | 16 | 81 | 앞머리와 가르마는 구분된다. 뒤쪽 결은 빛에 따라 뭉치고 귀 앞 선은 날카롭다. |
| 전신 비율 | 17 | 19 | 17 | 17 | 17 | 87 | 약 7.3등신이다. 샅과 허리 위치는 의복으로 추정했다. 손끝이 허벅지 위쪽에 머물고 정면에서 신발과 소매가 굵다. 앉은 자세에서는 배낭이 커 보인다. |
| 몸체 | 16 | 15 | 16 | 16 | 16 | 79 | 가슴과 골반이 구분되지만 어깨가 각지고 목이 짧아 보인다. 팔꿈치와 무릎을 굽힐 때 곡면 변화가 단순하다. |
| 손 | 16 | 16 | 16 | 16 | 15 | 79 | 전화기를 잡는 손목과 엄지가 보인다. 하품 때 입과 손 사이에 틈이 있고, 무기별 손가락 접촉은 근사한다. |
| 의상 | 16 | 17 | 16 | 15 | 16 | 80 | 지퍼와 양쪽 끈이 허리선에 맞는다. 소매와 몸통의 경계가 거칠고 바지 주름 간격이 일정하다. |
| 신발·배낭 | 17 | 17 | 18 | 18 | 17 | 87 | 앞코와 끈, 수납부는 구분된다. 발끝 모서리와 물병 고정띠가 단순하고 배낭의 부피감이 크다. |
| 동작 | 18 | 17 | 17 | 17 | 17 | 86 | 발과 이불 간격이 확보되고 통화와 회전 중 얼굴이 따라간다. 달릴 때 손이 펴지고 구르기에서 팔과 바닥이 가깝다. |

**합계 661/800, 평균 82.625점으로 통과**했다. 몸체와 손은 각각 79점이다. 이전 7개 부문 평균과는 항목 구성이 달라 직접 비교하지 않는다.

## 적용 방법

아래 절차는 향후 전신 Humanoid 캐릭터로 교체할 때 사용합니다. 현재 부분 모델은 `Humanoid Prefab`에 넣지 않습니다.
1. `Assets/_Game/Models/` 폴더에 Humanoid 캐릭터 모델(`.fbx` 또는 `.glb`)을 넣습니다.
2. Unity Inspector의 **Rig** 탭에서 `Animation Type = Humanoid`로 설정하고 **Apply**합니다.
3. 모델 프리팹을 `PlayerController`의 **`Humanoid Prefab`** 필드에 연결합니다.
   - `Humanoid Prefab`이 비어 있으면 기존 프로토타입 모델(`TravelerRig`)이 자동 사용됩니다.
   - 연결되면 `CharacterAvatarRig`가 기존 사각 모델을 숨기고 실제 3D 모델과 본 소켓(`RightHand`, `LeftHand`, `Head`, `LeftShoulder`)을 자동 바인딩합니다.

## Animator Controller 표준 파라미터
`CharacterAvatarRig`가 매 프레임 자동으로 전달하는 파라미터 이름입니다(존재하는 파라미터만 안전하게 갱신):
- `Speed` (`Float`): 초당 이동 속도 (`0` 정지, `~2.6` 걷기, `~6.5` 달리기)
- `IsSprinting` (`Bool`): 달리기 여부
- `IsCrouching` (`Bool`): 앉기/은신 여부
- `IsGrounded` (`Bool`): 접지 여부
- `IsRolling` (`Bool`): 구르기 여부
- `IsResting` (`Bool`): 침대·의자 휴식 여부
- `Surprised` (`Bool`): 오프닝 놀란 표정 여부
- `Hit` (`Trigger`): 피격 리액션

## 에셋·툴 역할 분담 (확정 방침)

장기 개발 기준으로 무료 에셋과 제작 툴을 역할별로 나눠 사용한다. 아래의 외부 도구와 에셋은 후보이며 비용과 사용 조건을 확인한 뒤에만 도입한다. 완성형 전신 캐릭터를 도입할 때 Humanoid 바인딩과 기존 상호작용을 다시 검증한다.

| 대상 | 방식 | 이유 |
| --- | --- | --- |
| 주인공 · 주요 동료 · 보스 | 툴 제작·커스텀 (Mixamo 베이스 + Blender / VRoid / 3D 생성 툴) | 화면에 가장 오래 크게 보이는 핵심 캐릭터. 개성과 표정(BlendShape) 확보 |
| 일반 좀비 10종 | Blender로 자체 제작한 의상과 코드로 만든 얼굴·팔다리 | 기존 자세와 팔레트를 공유하면서 어깨 폭과 등 곡선, 옷자락으로 유형을 구분 |
| 가구 · 건물 소품 · 무기 | 무료·표준 에셋 우선, 부족한 것만 Blender 제작 | 반복 배치되는 소품은 에셋 효율이 높음 |
| 애니메이션 | Mixamo 무료 모션 캡처 1세트 공용 재사용 | Humanoid 리타깃으로 모든 캐릭터가 같은 동작 세트 공유 |

- 외부 에셋을 도입할 때는 출처, 라이선스(CC0·Mixamo 약관·Asset Store EULA 등)와 사용 조건을 이 문서 하단 `에셋 출처` 표에 기록한다.
- 툴로 만든 커스텀 모델도 같은 Humanoid 뼈대와 Animator 파라미터를 사용해야 한다.
- 도입 전까지는 `ArenaModels.cs`의 코드 기반 프로토타입 모델을 대체용(fallback)으로 유지한다.

## 에셋 출처

| 에셋 | 출처 | 라이선스 | 사용 위치 |
| --- | --- | --- | --- |
| TravelerDetails.fbx | 프로젝트에서 직접 설계한 메시와 문양, tools/build_traveler.py | 자체 제작, 외부 모델·텍스처·모션 미포함 | 여행자와 거리 생존자, 벗어 둔 신발 |

## 재킷 목선과 좀비 체형

여행자의 목은 옷깃 두 겹이 원통으로 튀어나오던 부분을 없애고 피부에서 재킷으로 좁게 이어진다. 좀비는 사람의 골반과 무릎 높이에 가깝게 다리를 늘리고 머리와 상체를 줄였다. 양쪽 팔 높이와 목 기울기를 달리해 감염된 자세를 표현한다. 몽둥이는 자세별 손목과 함께 움직인다.

[목선과 체형 전후](field_checks/neck-and-undead-comparison.png) · [좀비 10종](field_checks/undead-human.png) · [재평가와 검증](../todo_logs/todo_log_2026-12-20.md#재킷-목선과-열-종류의-좀비-실루엣)

여행자는 666/800점으로 평균 83.25점, 좀비는 유형별 평균 82~85.5점이다. 무기와 손가락의 접점, 손목 높이 변화가 공격에 미치는 영향은 장시간 추격에서 추가 확인한다.
