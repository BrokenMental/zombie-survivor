# 3D 캐릭터 파이프라인 (Unity Humanoid 표준)

코드 기반 프로토타입 모델(`ArenaModels.cs`) 대신 외부 3D 캐릭터(`.fbx` / `.glb`)를 바로 교체·연동하기 위한 표준 규격입니다.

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

## 에셋·툴 권장 조합
- **주인공·동료·보스**: Mixamo 베이스 + Blender/VRoid 커스텀 (개성과 표정 BlendShape 확보)
- **좀비 10종·소품**: Quaternius / Mixamo / Asset Store 무료·표준 에셋에 색상·장비 소켓 조합
- **애니메이션**: Mixamo 무료 모션 캡처(`.fbx for Unity`, Humanoid)를 1세트 공용 재사용
