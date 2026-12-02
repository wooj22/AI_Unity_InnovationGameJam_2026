# design 인수인계

마지막 갱신: 12/02 16:00 (기획 팀장 2차)

## 하던 일과 중단 지점

- P-01 차징 찌르기 검수(5796597) 완료: 코드상 통과. 지적 1건 → MESSAGE_BUS m-007 (D-01에서 Hurt·Dead 전환은 EndWingSequence 경유). 체크리스트 결과 표 3절에 3행(코드 확인 / 시뮬 통과(dev) / 플레이 필요) 추가.
- P-02 완료 (노션): 04 §3 ICapturable 3인자, 04 §6-4 해제를 EndWingSequence 한 곳으로 기술, 15 Combat ICapturable 행·PlayerInputReader.Scripted·구현 현황(5796597), 체크리스트 0-1 방법에 Scripted 주입.
- 지금은 대기. 새 일을 만들지 않는다.

## 다음 할 일

1. **P-03** development 완료 알림 2건이 모이면 묶어 검수. 확인할 미해결 지적 3건:
   ① 피격 시 `ComboTracker.Break()` ② `PlayerInputReader.SetEnabled(bool)` (막힐 때 예약 입력 삭제, 문서 09 §7-3)
   ③ Charge/Wing/WingInterval → Hurt·Dead 전환이 `EndWingSequence`를 거쳐 포획 해제 (m-007)
2. **P-04** 빌드 후(12-03 18:00 이후): 발표 2·4·5장, AI 활용 내역서 최종 갱신.

## 미커밋·미연결

- `harness/MESSAGE_BUS.jsonl`: m-005·m-006(dev·art, 미커밋)과 내 m-007이 함께 미커밋. 남의 줄이 섞여 있어 design 커밋에서 뺐다. 다음 운영/개발 커밋에 같이 들어가면 된다.

## 주의할 점

- README 세션 표의 development id(local_6b614b43…)는 1차 세션이다. 2차는 local_7dc297b4… (m-007은 둘 다에 알렸다).
- **우정 확인 대기 2건**: 기획 초안 ver3 작성 주체(내역서 3절), 콘셉트를 떠올린 경위(발표 1장). 지어내지 않는다.
- 한도 분석 요지(문서 00 §7): 한도를 development에 몰아준다. design은 검수를 묶어서 짧게.
- 노션 편집: update_content는 정확한 문자열 일치. 표는 먼저 fetch. 윙/윈 혼동 주의.
- 검수는 코드를 고치지 않고 지적만. 문서가 틀렸으면 문서를 고친다.
- 노션 페이지 id: 04 = 4296c921-e70a-8157-b9f6-caa18a2e0739, 15 = 4296c921-e70a-8101-902d-f51a684b5ea6, 체크리스트 = 42a6c921e70a81c4892dcaacb4f219fc.
