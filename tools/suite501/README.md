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

Cycles의 절차 무늬, 거울 반사와 간접광은 Unity 재질에 베이크하지 않았다. Unity에서는 별도 조명, URP Lit과 투영 UV를 쓴다. 목재와 천에는 Unity에서 만든 별도 무늬를 적용한다. 21개 뼈로 구성한 시험 골격은 Generic으로 불러온다. 이동은 제한된 통로의 동작 검토용이다. 여닫기, 전투, 아이템 교체, 다른 지역, 저장 기능은 일반 게임에만 있다. 기존 장소의 충돌체와 상호작용 위치를 새 가구에 연결하기 전에는 일반 게임 모델을 교체하지 않는다.
