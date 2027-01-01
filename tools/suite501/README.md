# Seaview 501 원형

기존 모델, 재질, 사진, 외부 에셋을 읽지 않고 Blender에서 새 형상을 만든다. 일반 게임과 별도인 PC 시각 검토판이다. 새 여행자는 옷과 배낭을 착용한 성인 남성이다. 기존 게임의 의상 변경이나 도입 이벤트를 실행하지 않는다.

## 재생성

Windows, PowerShell 7.4 이상, Blender 5.3.0, Unity 6000.6.12f1을 사용한다. 프로젝트 루트에서 실행한다. 원본과 렌더는 로컬 전용 Builds/Suite501에 생성한다. 이 위치의 수동 편집본은 다른 이름으로 보존한 후 재생성한다.

```powershell
./tools/ValidationStorage.ps1
& 'C:/Program Files/Blender Foundation/Blender 5.3/blender.exe' --background --factory-startup --offline-mode -noaudio --python-exit-code 1 --python tools/suite501/studio.py -- save suite portrait figure reverse back cloth export
./tools/suite501/review.ps1
```

- studio.py가 빈 장면에서 재질과 모델링 함수를 정의하고 interior.py, traveler.py, skeleton.py를 차례로 실행한다. draft는 880×528, room은 인물을 제외한 객실 검사다. 최종 이미지는 1600×960이다.
- Seaview501.blend는 배치 및 자세를 포함한다. exchange.py는 내보내기 직전에 인물 변환과 포즈를 초기화해 Visitor.fbx와 Suite.fbx를 분리한다. 단위는 미터다. 재질별 선형 색상과 거칠기, 금속성, 발광은 Surfaces.json에 기록한다.
- review.ps1은 임시 프로젝트에 URP 설정과 위의 두 FBX를 넣는다. 검사 이미지 저장에만 필요한 Unity 내장 Image Conversion 1.0.0을 임시 매니페스트에 등록한다. 실제 게임의 패키지와 장면은 변경하지 않는다. 기존 Walkthrough 폴더가 있으면 덮어쓰지 않는다.
- 검토 중 화면을 확인하려면 -Inspect를 추가한다. inspect.txt에 표시된 첫 행의 폴더에서 화면을 검사한다. 두 번째 행에 지정된 파일에 retry를 쓰면 C# 스크립트를 다시 복사해 빌드하고, keep을 쓰면 성공한 검토판을 보존한다. 그 외 입력은 검사 종료다. 최종 복사 후 임시 프로젝트는 자동 정리된다.

## 비교 조작

Walkthrough/Seaview501.exe에서 숫자 1은 입구, 2는 인물 회전, 3은 침대 쪽에서 바라본 책상, 4는 전신을 보여 준다. 마우스 오른쪽 드래그는 회전, 휠은 거리 조절, WASD는 객실 중앙 이동, Esc는 종료다.

## 범위

Cycles의 절차 무늬, 거울 반사와 간접광은 Unity 재질에 베이크하지 않았다. Unity에서는 별도 조명, URP Lit과 투영 UV를 쓴다. 목재와 천에는 Unity에서 만든 별도 무늬를 적용한다. 새로 생성하는 원본의 골격은 손가락 30개를 포함한 51개 뼈이며 Generic으로 불러온다. 이전 독립 실행본은 21개 뼈를 유지한다. 이동은 제한된 통로의 동작 검토용이다. 여닫기, 전투, 아이템 교체, 다른 지역, 저장 기능은 일반 게임에만 있다. 기존 장소의 충돌체와 상호작용 위치를 새 가구에 연결하기 전에는 일반 게임 모델을 교체하지 않는다.

## 게임 장면에서 새 모델 검사

Windows용 캠페인 시험판에서는 실제 게임의 의상 전환과 무기, 적 행동 및 상호작용을 사용할 수 있다. 게임 본편과 별도로 보관한다. 위 독립 검토판의 저장 위치나 기존 실행본은 변경하지 않는다. PowerShell 7.4 이상과 Python 3의 py 실행기, 위 Blender와 Unity 환경이 필요하다.

```powershell
./tools/suite501/campaign.ps1 -Rules -Inspect -Survey
```

1. ValidationStorage가 이번 실행만을 위한 폴더를 만든다. 원본 Assets, Packages, ProjectSettings와 오디오 출처 문서를 복사한다. Blender에서 parts.py로 정점과 팔레트, 삼각형을 변환한다. 바지의 길이 좌표는 허벅지와 종아리 길이에 대한 비율이다.
2. campaign.py가 사본의 게임 코드에만 Coast.cs를 연결한다. 일반 빌드는 검사 자동화가 빠진다. Rules 옵션은 핵심 규칙과 Windows 이동 검사를 실행한다. Survey 옵션은 Inspect와 함께 사용하며 화면을 읽을 수 있도록 게임 창이 표시된다. 테스트는 무음이고 저장하지 않는다.
3. 콘솔에 표시된 작업 폴더에서 Study 아래의 BMP 61장과 검사 로그를 검토한다. inspect.txt 첫 행이 이번 작업 폴더 안의 새 확인 파일 경로이고 두 번째 행이 성공 여부다. 해당 확인 파일에 retry를 기록하면 모델부터 다시 생성하며 build는 코드만 다시 반영한다. interactive를 기록하면 화면 검사를 제거하고 다시 빌드한다. verify는 화면 검사 제거 후 규칙과 이동 검사까지 실행한다. 필요한 경우 rules로 최종 규칙과 이동을 재검사한다.
4. 검사 코드가 빠진 빌드가 성공했을 때 새 확인 파일에 keep을 기록하면 Builds/CoastContact에 남긴다. 다른 입력은 보관하지 않고 검사를 끝낸다. 기존 출력 폴더가 있으면 중단한다. 별도 검토 실행에는 -zs-no-save 인수를 사용한다.

시험판에서는 Blender 골격을 그대로 재생하지 않는다. 새 형상에 게임의 발 고정, 몸통 기울기, 팔과 손 제어, 장비 위치를 연결한다. 구조와 배치를 유지한 건축 부재와 소품의 일부를 교체했다. 기존 지형, 차량, 무기, 파손 건물, 일부 의상과 신체 부위는 그대로 남아 있다. 시험판은 콘텐츠 채택 전 비교용이다.

## 눈꺼풀과 손가락 검사

- 캠페인용 eyelids.py가 같은 눈 표면에서 눈꺼풀 높이 9단계와 정면·양옆·아래 시선을 계산한다. 감긴 상태는 시선과 무관하게 한 메시를 쓴다. 시험판에서는 표정·감김·시선·턱 조합을 캐시한다. 강제한 6개 눈 상태와 단독 손 3장, 권총 장면을 추가로 검사한다.
- 캠페인 손은 기존 전화기와 손목 좌표를 유지하고 손가락의 마디별 굽힘과 엄지 회전 시점을 달리한다. 파지 9단계의 정점과 법선을 한 번 계산하고 단계 사이를 보간한다. 원본 Blender의 51개 뼈를 실시간으로 재생하는 기능과는 별개다.
- 선택적인 오프라인 호환성 검사는 studio.py의 -- 다음에 motion-check와 검토 자료 폴더를 전달한다. [Ajian Motion 샘플](https://github.com/Ajian-Motion/ajian-motion/blob/bbd381aa89e019cecd084bd8466a87fe00a6977e/Motions/BVH/move/firstwalk.bvh)은 ajian-motion-firstwalk.bvh, [Handcraft 손 데이터](https://github.com/kevintngo/handcraft/blob/af2c578e6489afe88bf5dcc092a5da5cac11be68/library/hands.glb)는 handcraft-hands.glb 이름으로 읽는다. motion_check.py에서 원본 Git blob을 대조한다. 자료는 자체 게임과 저장소에 포함하지 않는다.
- 호환성 검사는 팔꿈치와 손가락의 회전 변화량만 자체 뼈에 전달한다. 축 방향을 포함한 전신 동작과 소품 좌표를 복원하지 않는다. 오프라인 시험은 사용 중인 캐릭터 파일을 저장하지 않는다.

## 손 접촉과 평지 보행 검사

검사 전용 Survey.cs는 29장에 권총 2장, 탄창 6장, 전화기 4장, 옷장 8장, 보행 12장을 더한다. 같은 정지 자세는 반복될 수 있어 새 파일 61개와 서로 다른 해시 55개 이상을 확인한다. 검사 로그에는 Contact 14행, Sole 24행과 전진 방향 내적을 남긴다.

- 손가락은 마디마다 8개 정점인 9개 단면과 끝점 2개를 기준으로 분리한다. 정점 순서 또는 손가락 수가 달라지면 Survey.cs도 수정한다.
- 거리는 손가락 표면 정점에서 방아쇠 중앙 구, 전화기와 탄창의 상자, 손잡이 타원 단면까지의 근사치다. 음수는 관통 후보를 뜻한다. 손잡이는 반지름 방향으로 재고 크기 변환을 적용한다. 손을 뻗고 놓을 때는 의도적으로 거리가 벌어진다. 삼각형 전체와 소품 모서리의 연속 충돌을 보장하지 않는다.
- 평지 기준은 캐릭터 루트에서 1m 아래다. 매 표본에서 양쪽 밑창 중 더 낮은 쪽이 기준과 4mm 넘게 벌어지면 오류로 기록한다. 계단·경사와 외부 모션의 축 변환은 별도 검사 대상이다.
