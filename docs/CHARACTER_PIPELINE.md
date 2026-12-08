# 3D 캐릭터 파이프라인 (Unity Humanoid 표준)

코드 기반 프로토타입 모델(`ArenaModels.cs`) 대신 외부 3D 캐릭터(`.fbx` / `.glb`)를 바로 교체·연동하기 위한 표준 규격입니다.

현재 여행자는 프로젝트에서 생성한 메시를 사용합니다. 얼굴과 머리, 손의 곡면을 다듬고 재킷과 소매에 직물 재질을 적용했습니다. 침대와 엄폐 자세에서도 서 있을 때와 같은 부드러운 표면 법선을 사용합니다. 501호의 가구와 바닥은 나무·직물·금속 질감의 자체 제작 텍스처를 공유합니다.

## 적용 방법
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

장기 개발 기준으로 무료 에셋과 제작 툴을 역할별로 나눠 사용한다. 모든 캐릭터는 위 Humanoid 규격을 따르므로, 에셋으로 먼저 완성한 뒤 핵심 캐릭터만 커스텀 모델로 교체해도 코드 수정이 필요 없다.

| 대상 | 방식 | 이유 |
| --- | --- | --- |
| 주인공 · 주요 동료 · 보스 | 툴 제작·커스텀 (Mixamo 베이스 + Blender / VRoid / 3D 생성 툴) | 화면에 가장 오래 크게 보이는 핵심 캐릭터. 개성과 표정(BlendShape) 확보 |
| 일반 좀비 10종 | 무료·표준 에셋 (Quaternius / Mixamo / Asset Store) + 색상·장비·체형 조합 | 수량이 많아 직접 제작 비용이 큼. 실루엣 구분은 조합으로 해결 |
| 가구 · 건물 소품 · 무기 | 무료·표준 에셋 우선, 부족한 것만 Blender 제작 | 반복 배치되는 소품은 에셋 효율이 높음 |
| 애니메이션 | Mixamo 무료 모션 캡처 1세트 공용 재사용 | Humanoid 리타깃으로 모든 캐릭터가 같은 동작 세트 공유 |

- 외부 에셋을 도입할 때는 출처, 라이선스(CC0·Mixamo 약관·Asset Store EULA 등)와 사용 조건을 이 문서 하단 `에셋 출처` 표에 기록한다.
- 툴로 만든 커스텀 모델도 같은 Humanoid 뼈대와 Animator 파라미터를 사용해야 한다.
- 도입 전까지는 `ArenaModels.cs`의 코드 기반 프로토타입 모델을 대체용(fallback)으로 유지한다.

## 에셋 출처

| 에셋 | 출처 | 라이선스 | 사용 위치 |
| --- | --- | --- | --- |
| (아직 없음) | | | |
