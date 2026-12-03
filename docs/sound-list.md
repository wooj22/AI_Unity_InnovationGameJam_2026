# 사운드 리스트 (건슈팅 버전)

2026-12-03 정리. `woo` 브랜치 건슈팅 사양(CLAUDE.md "게임 사양 요약") 기준으로 필요한 사운드 전체 목록이다.
생성 툴: ElevenLabs (SFX = Sound Effects, BGM = Music, 대사 = Text to Speech).
파일 위치: `Assets/_Project/08.Audio/<BGM|SFX|Voice>/<id>.mp3` (파일 이름 = id).

## 톤 가이드 (우정, 2026-12-03)

- 게임은 악몽 속에서 장난감들을 고어하게 썰어 버리는 **꽤 무거운 건슈팅 핵앤슬래시 액션**이다.
- **레트로**한 느낌을 살리되 **귀엽지 않게** 만든다. 지금 들어간 임시 리소스(오르골, 삑삑이, 뿅 소리)는 귀여운 쪽이라 쓰지 않는다.
- BGM은 '악몽'을 **멜로디로** 표현한다. 기억에 남는 단조 선율이 중심이고, 공포 앰비언트처럼 **너무 무섭거나 어둡게 가지 않는다**.
- 공통 키워드: 16-bit / retro synth, minor-key melody, driving, heavy, punchy. 피하는 키워드: cute, music box, lullaby, squeak, boing, toy, whimsical, horror ambience, jump scare.
- SFX는 묵직하고 단단하게 만든다. 총·폭발·고어는 저음 펀치를 살린 레트로 게임 질감, 장난감 재질(나무·스프링·도자기)은 귀여운 효과음이 아니라 부서지고 찢어지는 실제 소리로 낸다.

---

- **현재 상태**: 총성·재장전·폭발·몬스터 등장·증강 카드 소리는 코드 합성음(`CombatEffects.MakeSound`, `AugmentPicker.Sound`), 보스 처치음만 파일(`sfx_boss_die.wav`, 전기톱 프로토타입 합성음)이다. BGM은 파일만 있고 재생하는 코드가 없다. `08.Audio`의 나머지 wav는 전기톱 프로토타입 잔재다.
- **우선순위**: 1 = 반드시(타격감 핵심), 2 = 있으면 크게 좋아짐, 3 = 여유 있을 때.
- 길이는 초. `L` = 루프.

## BGM (Music)

| id | 우선 | 길이 | 쓰이는 곳 | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| bgm_title | 1 | 60 L | 타이틀 메뉴 | Retro 16-bit synth theme, memorable melancholic minor-key melody that feels like a strange dream, steady mid-tempo beat, warm analog synth pads and arpeggios, mysterious but not scary, not cute, seamless loop, instrumental |
| bgm_area1 | 1 | 24 L + 66 L | Stage 1·2. 앞 24초 오르골 도입부(독백·조작 연출 중 반복) → 지역 배너에서 비트 본편, 본편만 반복 | 구간 작곡 계획 `tools/elevenlabs/plan_bgm_area1.json` (오르골 melody + 첼로·피아노 + 라이브 드럼, 신스 없음) |
| bgm_area2 | 1 | 90 L | Stage 3·4 (깜짝 상자). 첫 박부터 오케스트라 히트와 드럼, 약 150 BPM, 오르골 도입부 없음 (12-04 우정: 1·2 도입부와 비슷하고 루즈해 교체, v2a 채택) | 구간 작곡 계획 `tools/elevenlabs/plan_bgm_area2.json` (토이 피아노·하프시코드 리드, 탐탐·스네어·태엽 래칫, 스타카토 저음 현, 금관 스탭, 신스 없음). 이전 프롬프트: Dark tense nightmare battle music for a castle hall full of jack-in-the-boxes, a twisted off-kilter music box melody over plucked pizzicato strings and low cello, live drums ... restrained and suspenseful not loud ... |
| bgm_area3 | 1 | 90 L | Stage 5·6 (도자기 인형). 처음부터 비트 | Dark tense nightmare battle music for a tower of porcelain dolls, an eerie music box and celesta melody in a dark waltz-like 6/8 feel, heavy live drums and timpani with a strong driving pulse from the very first second, low strings, soft distant wordless choir pad, minor key, organic acoustic instruments, building dread but restrained and not loud, strong beat for a gun-shooting hack-and-slash action game, not cute, not club, not EDM, no synth, seamless loop, instrumental |
| (기록) bgm_stage | - | 90 | 사용 안 함. 단일 스테이지곡 v2 (우정 12-03: 첫 버전이 클럽 같아 교체 → v2 "나쁘지 않은 방향, 비트감 더, 오르골 베이스 좋음, 너무 디지털" → Stage별 3곡으로 분리). v2의 50초 부근은 보스전 느낌으로 좋다는 의견 | Dark tense retro 16-bit synth track ... (v2) |
| bgm_boss | 1 | 90 L | Stage 7 보스전 | Epic retro boss battle, fast tempo, aggressive synth lead and distorted bass, dramatic minor-key melody with a regal menacing theme, heavy drums, intense and heroic, not cute, not horror, seamless loop, instrumental |
| bgm_ending | 1 | 45 | 보스 구출 엔딩: 아이가 빛의 문을 건너면 시작, 타이틀로 넘어가며 타이틀곡과 교차 페이드 | Bittersweet ending theme after a nightmare, a slow lonely music box melody joined by soft cello and felt piano, warm but sad, the child wakes up safe while the teddy bear stays behind forever, quiet and tender, minor key gently resolving toward major, no drums, not cute, not cheerful, not horror, instrumental |
| bgm_intro | 3 | 40 L | 오프닝 독백 | Quiet retro synth pad with a lonely minor-key melody, night before a battle, determined and melancholic, not scary, loop, instrumental |

## SFX — 플레이어 / 무기

| id | 우선 | 길이 | 쓰이는 곳 (코드) | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_ar_fire | 1 | 0.4 | AR 발사 (`CombatEffects` fireClip) | Single punchy assault rifle shot, heavy low punch, retro arcade gun texture, tight short tail |
| sfx_mg_fire | 1 | 0.3 | 기관총 발사 | Single heavy energy machine gun shot, gritty laser crack with bass punch, retro arcade, very short |
| sfx_shotgun_fire | 1 | 0.56 | 샷건 발사 | 짧고 굵은 폭음과 낮은 잔향을 합성한 WAV |
| sfx_shotgun_hit | 1 | 0.33 | 샷건 산탄의 첫 적 명중 | 둔탁한 충격음과 짧게 터지는 파편음을 합성한 WAV |
| sfx_bazooka_fire | 1 | 0.92 | 바주카 발사 | 짧은 격발음, 낮은 대포 울림과 돌벽 잔향을 합성한 WAV |
| sfx_explosion | 1 | 1.24 | 바주카 착탄 폭발 | 낮은 충격음에 돌 파편과 잔향을 합성한 WAV |
| sfx_reload_start | 1 | 0.6 | 재장전 시작 — 빈 탄창 빠짐 | Heavy gun magazine release and empty magazine hitting the floor, solid metallic clack |
| sfx_reload_insert | 2 | 0.5 | 재장전 중간 — 새 탄창 삽입 | Heavy rifle magazine slammed into the gun well, single firm dull metallic clack with a dark low thud, retro gritty, short (적용) |
| sfx_reload_complete | 1 | 0.5 | 재장전 완료 — 노리쇠 | Gun bolt charging handle rack, crisp heavy metallic slide |
| sfx_shotgun_pump | 2 | 0.7 | 샷건 발사 뒤 | Heavy pump-action shotgun rack, slide back and forward, deep worn metallic clunk-chak, gritty dark retro, no reverb (적용) |
| sfx_dry_fire | 2 | 0.3 | 장전 중 사격 시도 ('장전중' 팝업) | Empty gun trigger dry fire click, dull metallic, short (적용) |
| sfx_weapon_switch | 2 | 0.4 | 무기 교체 [1~4]·휠 | Switching weapons, heavy metal gun handling and a solid lock click, short (적용) |
| sfx_casing | 3 | 0.5 | AR 탄피 | Single small brass bullet casing dropping on dark stone floor, two dull short metallic ticks, quiet, gritty (적용) |
| sfx_bullet_wall | 2 | 0.4 | 탄이 벽에 맞음 | Bullet impact on stone wall with a short ricochet and small debris, punchy and short (적용) |
| sfx_footstep | 3 | 0.5 | 플레이어 발걸음 | Footstep on stone floor, sharp heel tap and gritty scuff, close-miked, clear in the high mids, game UI-style footstep sound, no low end, short and dry (적용, 기존 저음 버전이 안 들려 교체) |
| sfx_dash_roll | 1 | 0.5 | Space 구르기 | Fast heavy body roll on stone floor, cloth whoosh and thud |
| sfx_dash_shoot | 2 | 0.6 | 사격 중 대시 (보라 잔상) | Quick dark backward whoosh of shadow energy, low distorted retro synth swoosh with a gritty tail, ominous, short (적용) |
| sfx_player_hurt | 1 | 0.5 | 플레이어 피격 | Heavy body hit, thick fabric tearing with a dull punch |
| sfx_player_die | 1 | 1.5 | 플레이어 사망 | Body torn apart, fabric ripping and stuffing bursting, heavy final thud |
| sfx_low_health | 3 | 1.0 (0.045초부터 0.55초만 사용) | 체력 1 화면 박동 (`HitVignette` 맥박 0.6초 주기마다 한 번) (적용) | Single slow heavy muffled heartbeat, one deep low lub-dub thump then silence, dark and tense, no music, no reverb |

## SFX — 레일 모드

| id | 우선 | 길이 | 쓰이는 곳 | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_rail_deploy | 2 | 1.0 | [Ctrl] 궤도 전개 | Heavy mechanical transformation, gears grinding and tank treads unfolding with sparks and a hydraulic clunk (적용) |
| sfx_rail_loop | 2 | 2.0 L | 주행 중 (12-04 우정: 전기톱 날 레일에 맞춰 교체, v2a 채택) | Aggressive chainsaw engine at full throttle, high-pitched whining revving motor with spinning saw chain buzzing, over a low rumble of small metal tank treads rolling on stone, continuous steady sound, no start, no stop, seamless loop (적용, GameAudio.StartLoop) |
| sfx_rail_retract | 2 | 1.0 | 궤도 접기 | Heavy mechanical folding with pressurized steam hiss release (적용) |
| sfx_rail_ram | 2 | 0.5 | 몬스터·보스 박치기 | Brutal metal crash impact into a body, heavy thud with sparks and wet gore (적용) |
| sfx_rail_ready | 3 | 0.5 | 쿨타임 완료 | Short low mechanical lock-in clunk with a dark retro synth blip, ready signal, not cheerful (적용) |

## SFX — 몬스터

| id | 우선 | 길이 | 쓰이는 곳 | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_enemy_hit | 1 | 0.3 | 총알 명중 (공용) | Bullet hitting flesh, wet heavy squelch impact, short |
| sfx_gore_burst | 1 | 0.8 | 처치 파열 공용 | Gory splatter burst, wet flesh explosion, brutal |
| sfx_soldier_spawn | 2 | 0.8 | 병정 등장 (기동음) | Rusty clockwork mechanism grinding to life, heavy ratchet clicks and a wooden footstep thud (적용) |
| sfx_soldier_windup | 2 | 1.0 | 파랑 병정 태엽 감기 | Rusty clockwork key winding under heavy tension, fast grinding ratchet clicks, strained old metal spring, dark retro game sound effect, no music (적용) |
| sfx_soldier_die | 1 | 0.8 | 병정 처치 | Wooden body smashed apart, wood splintering, gears scattering and wet splat |
| sfx_box_land | 2 | 0.5 | 깜짝 상자 낙하 착지 | Heavy wooden crate slamming onto stone floor, deep thud with a spring rattle (적용) |
| sfx_box_open | 1 | 0.6 | 상자 뚜껑 열림 (boxPopClip) | Wooden lid bursting open with a violent metal spring snap and creak |
| sfx_box_dash | 2 | 0.6 | 상자 점프 돌진 | Heavy coiled metal spring violently launching a wooden crate, short low thump and fast air whoosh, dark retro game sound effect, not cartoon (적용) |
| sfx_box_die | 1 | 0.8 | 상자 처치 | Wooden crate breaking apart, springs tearing loose and wet splat |
| sfx_doll_spawn | 2 | 0.8 | 인형 등장 | Porcelain doll rising, ceramic grinding and cracking with an unsettling creak, dark (적용) |
| sfx_doll_blink | 2 | 0.6 | 금색 인형 순간이동 | Short eerie teleport, cracked porcelain chime reversed into a dark distorted retro synth warp, quick and unsettling, game sound effect (적용) |
| sfx_doll_die | 1 | 0.8 | 인형 처치 | Porcelain shattering with wet stuffing splat |
| sfx_last_kill | 2 | 1.5 | 마지막 적 슬로모션 파열 (`RoomController.BeginFinalKill`) (적용) | Slow motion heavy gore impact, a deep bass drop with a dull muffled boom and a wet flesh burst, time slowing down, dark and visceral, no music |

## SFX — 보스

| id | 우선 | 길이 | 쓰이는 곳 (`BossController`) | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_boss_appear | 1 | 2.0 | 등장 연출 | Giant king appears, deep distorted roar with heavy rumble and retro synth stinger |
| sfx_boss_summon | 1 | 1.2 | 소환 시전 (TODO D-11 자리) | Dark summoning spell, rising distorted synth whoosh with deep bass |
| sfx_boss_shadow | 3 | 0.8 | 부하 바닥 그림자 예고 | Dark shadow spreading on a stone floor, low ominous rumble swelling with a soft dark whoosh, retro game sound effect, subtle (적용) |
| sfx_boss_smoke_out | 2 | 1.0 | 연기로 사라짐 | Thick smoke dispersing, heavy dark whoosh |
| sfx_boss_smoke_in | 2 | 1.0 | 연기에서 다시 나타남 | Smoke swirling together and bursting outward, heavy reappear impact |
| sfx_boss_phase.wav | 1 | 2.56 | 2·3페이즈 전환 | ElevenLabs. 일그러진 괴물 비명과 깊은 울부짖음을 겹친 분노의 포효(보스 사망음 톤). |
| sfx_boss_phase_charge.wav | 1 | 1.6 | 2·3페이즈 전환 시작 | ElevenLabs. 낮은 으르렁거림이 커지며 포효로 차오른다. |
| sfx_boss_phase_aftershock.wav | 1 | 1.76 | 전환 충격 약 0.65초 뒤 | ElevenLabs. 포효가 석조 왕좌방에 울리는 낮은 잔향과 돌 떨림. |
| sfx_boss_die | 1 | 3.0 | 처치 연출 (deathSound, 기존 wav 교체) | Giant monster dying, distorted scream, body bursting with gore and heavy implosion |
| sfx_crown_drop | 2 | 1.0 | 왕관 떨어짐 | Heavy metal crown falling and bouncing on stone floor |
| sfx_cage_open | 1 | 1.5 | 구출 엔딩 새장 열림 (`BossRescue`) | Heavy rusty iron cage door unlocking with a clank and creaking slowly open, dark and heavy |
| sfx_portal_open | 1 | 2.0 | 구출 엔딩 빛의 문 등장 | A warm soft glowing doorway of light opening in a dark castle, slow ethereal swell with a low soft choir pad, hopeful but quiet, not cute, no sparkle, no chimes |
| sfx_child_wake | 1 | 2.0 | 구출 엔딩 아이가 깨어남 | Waking up from a nightmare, a gentle soft warm swell resolving into calm silence, quiet and tender, not cute, no chimes, no bells |

## SFX — 진행 / UI

UI는 레트로 신스 질감으로 짧고 단단하게. 반짝이·뿅 소리는 쓰지 않는다.

| id | 우선 | 길이 | 쓰이는 곳 | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_stage_banner | 2 | 1.5 | 지역 이름 배너 (`RoomHud.OnEntered`) (적용) | Dark retro 16-bit stinger, heavy ominous low minor chord hit on a gritty bitcrushed synth with a deep distorted bass boom and a short dark reverb tail, grim, not cheerful, not cute, no sparkle, no chime |
| sfx_wave_start | 2 | 1.0 | 웨이브 시작 (`RoomController` 매 웨이브) (적용) | Short aggressive dark retro 16-bit warning hit, low distorted synth alarm blast with a heavy bass thump, menacing and tense, not cheerful, no beeping melody, no chime |
| sfx_stage_clear | 1 | 2.0 | 방 클리어 (증강 카드가 뜨는 순간과 겹침. 우정 12-03: 첫 버전이 화사·귀여워 교체) | Dark retro 16-bit stinger after a battle, slow low descending minor chord on a gritty bitcrushed synth with a deep distorted bass drone and a heavy low boom, ominous and grim, not triumphant, not cheerful, not cute, no major chord, no sparkle, no chime, no bells |
| sfx_gate_open | 1 | 2.0 | 대문 열림 (`StageSequence`) | Heavy wooden castle doors grinding open, deep creak and rumble |
| sfx_game_over | 2 | 2.0 | 사망 후 검은 페이드 (파츠 운반이 끝나고 페이드 직전) (적용) | Dark retro 16-bit game over stinger, slow descending heavy minor chord on a gritty bitcrushed synth over a deep distorted bass drone fading into silence, grim and mournful, not cheerful, not cute, no chime |
| sfx_card_appear | 1 | 1.0 | 증강 카드 솟아오름 (appearClip) | Dark retro 16-bit low ominous synth swell with a deep reverse whoosh, cards rising from shadow, gloomy, not cheerful, no sparkle, no chime |
| sfx_card_flip | 1 | 0.5 | 카드 뒤집힘 (flipClip) | Short dark retro 8-bit card flip, low muted snap with a gritty bitcrushed thud, gloomy, not cheerful, no bell |
| sfx_card_hover | 1 | 0.5 | 카드 강조 (hoverClip) | Very short low dark retro UI tick, muffled bitcrushed blip, subtle and ominous, not cheerful |
| sfx_card_pick | 1 | 1.2 | 카드 선택 (pickClip) | Dark retro 16-bit power acquired stinger, heavy low minor chord hit with distorted bass and a deep gong-like impact, ominous and powerful, not cheerful, no sparkle, no chime (우정 12-03: 증강 SFX 발랄함 → 어두운 레트로로 교체) |
| sfx_ui_move | 2 | 0.5 | 메뉴 이동 (타이틀·일시 정지·설정, 방향키 위아래·마우스 올림) (적용) | Single very short low dark retro 8-bit menu cursor tick, one muted bitcrushed square-wave click followed by silence, subtle and gloomy, not cheerful, no melody, no reverb tail |
| sfx_ui_click | 1 | 0.3 | 메뉴 결정 | Solid retro UI confirm, short punchy synth hit |
| sfx_game_start | 1 | 2.5 | 타이틀 "게임 시작" (`TitleScreen.StartGame`, 타이틀곡은 줄인 채 Castle로) | Entering a nightmare, dark retro 16-bit start stinger, a heavy low boom followed by a deep descending distorted synth swell and a distant broken music box note fading into darkness, ominous and powerful, not cheerful, not cute, no sparkle, no chime (적용) |
| sfx_ui_pause | 3 | 0.5 | Esc 일시 정지 열기·닫기 (적용) | Short muffled low dark retro whoosh, a deep filtered synth sweep downward like sound being muffled underwater, gloomy, not cheerful, no chime |
| sfx_tutorial_pop | 3 | 0.5 | 튜토리얼 팝업 (`ControlsTutorial.ShowStep`) (적용) | Short low dark retro 8-bit UI notification pop, a muted low synth pluck with a soft bitcrushed thud, gloomy, not cheerful, not cute, no bell |
| sfx_dialogue_blip | 1 | 0.5 (0.05초부터 0.08초만 사용) | 독백 타이핑 한 글자 (대화창 공용: 독백·온다·구출 대사) | Single extremely short low retro 8-bit text typing blip, one tiny muted square-wave tick lasting about 30 milliseconds followed by silence, dark and soft, not cheerful, not cute, no melody, no reverb tail |
| sfx_dialogue_next | 1 | 0.5 | 대사 넘김 [Space] | Short low dark retro 8-bit dialogue advance sound, a muted low two-step descending blip, soft and gloomy, not cheerful, not cute, no bell |

## 앰비언스

| id | 우선 | 길이 | 쓰이는 곳 | ElevenLabs 프롬프트 |
|---|---|---|---|---|
| sfx_amb_castle | 3 | 20 L | Stage 배경 (BGM 아래 작게) | Dark empty castle interior ambience, low distant wind through stone halls, faint creaking old wood far away, quiet and subtle, steady, no music, no voices (적용, loop) |

## 대사 (Text to Speech, 선택)

오프닝 독백(`IntroMonologue`) 5줄 + '온다...'. 테디 목소리: 낮고 차분하게 단호한 목소리(귀엽지 않게). 한국어(eleven_multilingual_v2).

| id | 대사 |
|---|---|
| vo_intro_1 | ……주인님의 울음소리가 들렸어. |
| vo_intro_2 | 악몽의 왕이 그 아이를 장난감 성 깊은 곳으로 끌고 가 버렸어. |
| vo_intro_3 | 나는 솜으로 채운 곰인형일 뿐이지만… |
| vo_intro_4 | 오늘 밤만큼은, 내가 주인님을 지킬 차례야. |
| vo_intro_5 | 기다려. 악몽 끝까지 가서라도 꼭 데리고 나올게. |
| vo_wave_cue | 온다... |

## 합계

BGM 5, SFX 60, 앰비언스 1, 대사 6. 우선 1만 하면 BGM 3 + SFX 24.

## 2026-12-04 효과음 교체 (우정 청취 검토)

우정이 SFX 목록 페이지에서 바꿀 소리를 골라 방향을 정했고, Claude가 ElevenLabs `text_to_sound_effects`로 다시 만들어 같은 파일명으로 덮어썼다. 아래 프롬프트가 위 표의 프롬프트를 대신한다. 이전 파일은 `Logs/elevenlabs/v1_backup`(최초본), `v2_backup`(1차 교체본)에 있다.

- 공통 방향: 장난감 성·악몽 톤, 귀에 거슬리는 고음 줄이기. UI는 장난감·태엽, 대화는 타자기, 전투·연출은 묵직한 저음. 발레리나 인형(Stage 5·6)은 Area3 BGM처럼 셀레스타·성가대의 성스러운 톤.
- SoundBank 조정: `sfx_dialogue_blip` trimStart 0.046 / trimLength 0.06 (새 소리의 타격 위치에 맞춤), `sfx_card_hover` trimStart 0.205 (앞쪽 무음 제거), `sfx_box_open` volume 0.5 / minInterval 0.12 (동시 다발 방지).
- 프롬프트에 quiet를 넣으면 ElevenLabs가 거의 무음(최대 1% 미만)을 만들 때가 있다. 조용한 소리는 프롬프트 대신 SoundBank volume으로 줄인다.

| 파일 | 길이(초) | 프롬프트 |
|---|---|---|
| sfx_dash_roll | 0.6 | teddy bear tumbling and rolling fast across a wooden floor, plush body thudding and fabric brushing as it rolls over, quick dodge roll |
| sfx_player_hurt | 0.7 | wet gory blood splatter with a heavy dull thud into a stuffed plush body, short squelch and blood spray, game player hurt, low and meaty, no high pitched tones |
| sfx_boss_phase | 2.6 | Giant nightmare monster enraged roar, distorted inhuman scream of fury, layered demonic shriek and deep bellow, monstrous, terrifying, not human voice, heavy low impact at start, cinematic horror boss |
| sfx_boss_phase_charge | 1.6 | Giant enraged monster king starting to roar, deep furious guttural growl swelling louder and higher, breath building into a scream of rage, huge chest, cinematic, no music, no magic sparkle |
| sfx_boss_phase_aftershock | 1.8 | Deep rumbling echo tail of a giant monster roar fading in a vast stone throne hall, low ground tremor, stones rattling, ominous, no music |
| sfx_stage_clear | 2.5 | heavy low drum hit and deep bass swell resolving, a dark detuned music box phrase slowly winding down, room cleared in a nightmare toy castle, ominous victory, not cheerful |
| sfx_card_pick | 0.6 | picking up a single paper playing card from a table, quick card slide and a crisp soft paper snap as it is lifted into the hand, short, natural, close-up (3차 확정. 도장 버전은 저음이라 게임에서 안 들려 폐기) |
| sfx_ui_click | 0.5 | small soft wooden toy block click, dull and warm, very short menu button press, quiet |
| sfx_card_appear | 1.0 | old wooden toy chest creaking open slowly with a low eerie whoosh, cards rising out of darkness, nightmare toy box, soft and dark |
| sfx_card_flip | 0.5 | single thick paper card flipping over with a soft dull flap, short, quiet |
| sfx_card_hover | 0.5 | very short soft paper card edge brushing against another card, tiny dry swish, quiet, starts immediately (2차) |
| sfx_dialogue_blip | 0.5 | single old mechanical typewriter key strike, one crisp short clack, dry close-up, no bell, no carriage return, starts immediately (2차) |
| sfx_dialogue_next | 0.5 | soft low cushioned thump of a hand pressing a plush pillow, slightly firmer than a tap, short dialogue advance sound, muffled |
| sfx_boss_smoke_out | 1.2 | dark magical body dissolving into thick black smoke, deep whoosh bursting outward with a low rumble, evil sorcerer vanishing, heavy |
| sfx_boss_smoke_in | 1.2 | thick black smoke swirling and sucking inward then a deep heavy thump as an evil king reforms, low dark whoosh, ominous reappearance |
| sfx_crown_drop | 1.5 | heavy wooden royal staff dropping onto a stone floor, deep dull clunk, one bounce, then rolling to rest, low and weighty |
| sfx_rail_loop | 2.0 (loop) | heavy toy tank treads rolling continuously, deep mechanical rumble with grinding metal gears, steady low engine drone, seamless loop |
| sfx_stage_banner | 2.0 | a low dark drum hit with a slow eerie detuned music box phrase rising, entering a new room in a nightmare toy castle, ominous title reveal |
| sfx_wave_start | 1.5 | deep ominous war drum double hit with a low rumble swell, enemies coming, dark heavy horror game wave start, no high tones |
| sfx_game_over | 3.0 | a music box winding down and slowing to a dying stop, then a deep heavy low boom fading into darkness, tragic nightmare game over |
| sfx_ui_move | 0.5 | tiny soft wooden tick, very quiet and very short menu cursor move, muted, no ringing |
| sfx_ui_pause | 0.7 | a wind-up music box abruptly stopping with a soft mechanical clunk, game paused, quiet and short, slightly eerie |
| sfx_tutorial_pop | 0.6 | a small toy jack in the box spring popping up softly with a dull wooden knock, short and muffled, popup notification, not shrill |
| sfx_low_health | 0.6 | single deep muffled heartbeat thump, heavy low bass, close and tense, low health warning, no high frequencies |
| sfx_shotgun_pump | 0.6 | heavy pump action shotgun racking, solid deep metal chunk chunk, weighty and mechanical, short, low end |
| sfx_dash_shoot | 0.6 | fast heavy backward leap and slide, strong low whoosh with a dull plush body landing thud on wood, quick evasive dash |
| sfx_box_dash | 0.6 | wooden toy box lunging forward fast, deep heavy whoosh with a creaking spring launch and low rattle, aggressive charge, low end |
| sfx_game_start | 2.0 | deep heavy low boom with a creepy detuned music box note and a slamming heavy castle door, beginning a nightmare, dark and weighty game start |
| sfx_box_open | 0.8 | jack in the box opening, wooden lid snaps open and a metal coil spring shoots up with a short vibrating spring rattle, realistic toy foley sound effect (3차 확정. 여러 개가 한꺼번에 열려 SoundBank volume 0.5, minInterval 0.12) |
| sfx_doll_spawn | 1.2 | porcelain music box ballerina slowly rising, a soft ethereal celesta arpeggio with a distant wordless choir breath, delicate porcelain creak, sacred and eerie |
| sfx_doll_blink | 0.8 | ballerina doll pirouette vanishing, a quick airy swirl with a shimmering descending celesta glissando and a faint choir whisper, short teleport, ethereal and holy |
| sfx_doll_die | 1.2 | porcelain ballerina doll shattering, sharp but low ceramic break with soft stuffing burst, followed by a single sad celesta note and a fading distant choir breath, sacred and tragic |

### 2026-12-04 발레리나 인형 소리 (패턴 변경 후, 죽음 C, 돌진은 바람 소리 S)

- `sfx_doll_die` (DollDie): "Fragile porcelain cracking then bursting into small pieces, delicate ceramic shards raining down, with a detuned music box chime snapping off. Creepy and sad." 1.6초
- `sfx_doll_blink` (DollBlink, 이제 금색 인형 **돌진음**): "A gentle real breeze brushing past the ear as a figure glides by, soft airy hwiik with a light fabric flutter, smooth and graceful, realistic field recording." 0.7초 (우정: 휘두르는 소리가 아닌 우아하고 현실적인 휘익). 뱅크 trimStart 0.05, 볼륨 0.9. "soft·gentle·quiet" 류 문구는 거의 무음이 나오기 쉬워 후보 여럿이 탈락했다 (dash6/Q·R·U)
- 후보와 이전 파일: `Logs/elevenlabs/doll2/{die,dash,dash2~dash6}/` (dash6/S 적용, old.mp3는 교체 전)

### 2026-12-04 기초 조작 팝업 소리 교체 (우정 B 선택)

- `sfx_tutorial_pop` (TutorialPop): 깜짝 상자 용수철 소리가 어색하다는 의견으로 교체. "A paper note card snapping open in front of you, crisp paper flick with a light whoosh, short UI popup sound, realistic." 0.5초
- 앞 무음 0.1초를 잘라 내고 피크 0.89로 맞춘 WAV(`sfx_tutorial_pop.wav`, 0.17초)로 넣었다. mp3는 지웠고 `SoundBankBuilder`의 WAV 목록에 TutorialPop을 추가. 뱅크 볼륨 0.7, trimStart 0
- 후보 A(오르골 한 음)·C(시간 정지 유리 종)·D(나무 실로폰)와 교체 전 파일: `Logs/elevenlabs/tutpop/`
