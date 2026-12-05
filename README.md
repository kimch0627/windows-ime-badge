# ImeBadge — 한/영 입력 상태 배지

Windows 10/11에서 **글자를 입력하기 전에** 지금 키보드가 한글인지 영문인지 알 수 있도록,
텍스트 커서(caret) 바로 옆에 작은 배지(`한` / `a`)를 띄워 주는 프로그램입니다.

![ImeBadge 테마와 캐릭터 배지 예시](docs/images/hero.png)

<sub>앱의 배지 렌더러로 그린 그림입니다(배율 125%). 글자 모양은 Windows 글꼴·배율에 따라 조금 다를 수 있습니다.</sub>

```
  안녕하세요|한        ← 한글 모드 (파란 배지)
  hello|a             ← 영문 모드 (회색 배지, Caps Lock 이 켜지면 A + 밑줄, Shift 를 누르고 있으면 A + 왼쪽 아래 ▲)
                         Insert 로 겹쳐 쓰기를 켜면 배지 오른쪽 아래에 작은 네모 ■
```

무료이며 소스가 공개되어 있습니다(Apache License 2.0). 개인정보를 수집하지 않습니다([PRIVACY.md](PRIVACY.md)).
설정 창·메뉴는 한국어와 영어를 지원합니다(Windows 표시 언어를 따르며 설정에서 바꿀 수 있음). *The UI is available in English: Settings → General → Language.*

## 처음 쓰는 분을 위한 설명

키보드 왼쪽 아래의 **한/영 키**는 조명 스위치 같아서, 지금 어느 쪽으로 눌려 있는지
눈으로 확인할 방법이 없습니다. 그래서 글을 쓰기 시작한 뒤에야 "ㅗㄷㅣㅣㅐ" 같은 오타를
보고 알아채게 됩니다. 이 프로그램은 그 스위치 상태를 0.1초마다 확인해서, 커서 옆에
조그맣게 써 줍니다. 커서가 없는 곳(바탕화면, 그림 등)에서는 저절로 사라집니다.

### 설치

GitHub **[Releases](https://github.com/kimch0627/windows-ime-badge/releases)** 페이지에서 받습니다. 세 가지 중 하나면 됩니다.
파일 이름의 `<arch>` 는 PC 의 CPU 종류입니다. 보통의 인텔·AMD PC 는 **x64**, Snapdragon 같은 ARM 노트북(Copilot+ PC 등)은 **arm64** 를 받습니다.
(설정 → 시스템 → 정보 → "시스템 종류" 에서 확인. 32-bit Windows 는 지원하지 않습니다.)

| 파일 | 어떤 분께 | 비고 |
|---|---|---|
| `ImeBadge-Setup-<버전>-<arch>.exe` | **대부분의 분. 권장** | 설치 프로그램. 관리자 권한 불필요. 자동 시작·바로 가기 옵션. 제거는 Windows 설정 → 앱에서 |
| `ImeBadge-win-<arch>-selfcontained.exe` | 설치 없이 그냥 실행하고 싶은 분 | 약 19 MB 단일 파일. 아무 폴더에 두고 실행 |
| `ImeBadge-win-<arch>.exe` | PC에 .NET 8 데스크톱 런타임이 이미 있는 분 | 약 200 KB. 없으면 실행 시 설치 안내 창이 뜸 (`winget install Microsoft.DotNet.DesktopRuntime.8`) |

ARM64 PC 에서 x64 파일을 받아도 Windows 의 x64 에뮬레이션으로 동작하지만, arm64 파일이 더 빠르고 배터리를 덜 씁니다.

winget 을 쓰신다면 (등록 심사가 끝난 뒤부터):

```powershell
winget install kimch0627.ImeBadge
```

처음 실행하면 Windows SmartScreen 이 "알 수 없는 게시자" 경고를 띄울 수 있습니다(아직 코드 서명 전).
**추가 정보 → 실행** 을 누르면 됩니다. 파일이 바뀌지 않았는지 확인하려면 Release 의 `SHA256SUMS.txt` 와 비교하세요.

| 언제 | 어디서 받나 (모두 Releases 탭) |
|---|---|
| `v1.2.3` 형태의 태그 | 그 버전의 **정식 Release**. 프로그램의 "업데이트 확인"은 이것만 봅니다 |
| `main`에 제목이 `release: v1.2.3`로 시작하는 커밋 푸시 | 워크플로가 `v1.2.3` 태그를 만들고 정식 Release 생성 (태그를 직접 푸시할 수 없는 환경용) |
| `main`에 푸시 | `latest` 사전 릴리스가 항상 최신 빌드로 갱신됨 |
| 다른 브랜치에 푸시 | `dev-<브랜치명>` 사전 릴리스가 그 브랜치의 최신 빌드로 갱신됨 |

### 사용법

1. 실행하면 작업 표시줄 오른쪽 트레이에 파란 커서 모양 아이콘이 생깁니다. Windows 11 은 새 아이콘을 처음에 **^**(숨겨진 아이콘) 안에 넣으니,
   보이지 않으면 ^ 를 누르고 아이콘을 작업 표시줄로 끌어다 놓으세요. 첫 실행이면 안내 풍선과 함께 설정 창이 열리고,
   맨 위 **시작하기** 카드가 이 내용을 안내합니다([안내 닫기]로 닫고, 정보 페이지에서 다시 볼 수 있음).
2. 메모장을 열고 한/영 키를 눌러 보세요. 커서 옆 배지가 `한` ↔ `A`로 바뀝니다. 트레이 아이콘도 같이 `한`/`A` 로 바뀌어,
   배지가 뜨지 않는 앱(터미널 등)에서도 트레이만 보면 상태를 알 수 있습니다. 입력 위치가 없으면 커서 모양 아이콘으로 돌아갑니다.
3. 트레이 아이콘을 **클릭**(또는 더블클릭)하면 설정 창, **우클릭**하면 메뉴가 열립니다. 아이콘 위에 마우스를 올리면 현재 상태가 툴팁으로 보입니다.

| 트레이 메뉴 | 설명 |
|---|---|
| 현재: 한글 입력 | 맨 윗줄은 현재 상태 안내(누를 수 없음) |
| 일시 중지 (Ctrl+Alt+H) | 배지를 잠시 끕니다. 화면 공유·게임 중에. 아이콘이 회색 + 일시 정지 표시(‖)로 바뀝니다 |
| 일정 시간 일시 중지 ▸ 30분 동안 / 1시간 동안 | 그 시간이 지나면 저절로 다시 켭니다. 그동안 상태 줄·툴팁에 "오전 10:55까지 일시 중지". 단축키나 [일시 중지]를 누르면 바로 다시 켬. 프로그램을 다시 시작하면 켜진 상태로 시작 |
| 설정... | 아래 설정 창 |
| 테마 | 클래식(기본) / 벚꽃 / 캔디 / 민트초코 / 미드나잇. 항목마다 그 테마의 배지 그림이 보입니다 |
| 모양 / 위치 / 크기 / 불투명도 | 자주 쓰는 항목을 메뉴에서 바로. 설정 창에서 프리셋에 없는 값을 골랐으면 "사용자 지정 (90%)" 로 표시 |
| 표시 방식 | 늘 보이기 / 타이핑 중에는 옅게 / 한/영이 바뀔 때만 잠깐 (설정 창 표시 페이지와 같은 설정) |
| 로그인 시 자동 시작 | 체크하면 Windows 에 로그인할 때 같이 실행됩니다 |
| 업데이트 확인 | 새 정식 버전이 있으면 **지금 업그레이드**(자동 다운로드 → 적용 → 재실행) / 다운로드 페이지 열기 / 나중에 / 이 버전 건너뛰기 중에서 고릅니다 |
| 정보... | 설정 창의 **정보** 페이지: 버전, 새 버전 확인, 설정·로그 폴더 열기, 진단 정보 복사 |

### 설정 창

Windows 11 설정 앱처럼 왼쪽 메뉴에서 페이지(**모양 · 표시 · 일반 · 제외 앱 · 배지가 안 뜬 앱 · 실험 기능 · 정보**)를 고르고, 항목마다 아이콘·이름·설명이 붙은 카드로 보여 줍니다.
Ctrl+Tab / Ctrl+Shift+Tab 으로 다음·이전 페이지로 옮기고, 창 크기를 바꾸거나 최대화할 수 있습니다.

| 페이지 | 항목 | 설명 |
|---|---|---|
| 모양 | 미리보기 | 현재 설정으로 실제 렌더러가 그린 배지. 왼쪽은 밝은 배경(메모장), 오른쪽은 어두운 배경(VS Code 등). 작은 편집기처럼 여러 줄 글 위에 그려 배지가 옆줄 글자를 얼마나 가리고 얼마나 비치는지 보임. 한글 줄과 영문 줄은 평소 모습(`한`/`a`)이고, Caps Lock 표시를 켰으면 구석에 "Caps Lock 켜짐" 배지가 작게 보임(자리가 없으면 생략). 페이지 제목 아래에 고정되어 아래 항목을 스크롤해도 늘 보이고, 아래 항목과는 경계선으로 나뉨. [접기]로 제목 줄만 남길 수 있고, 창이 낮으면 다른 항목과 함께 스크롤됨 |
| | 테마 | 배지 색·질감과 설정 창·메뉴 색을 한 벌로: 클래식(기본, Windows 11 강조색) / 벚꽃(파스텔) / 캔디(젤리 광택) / 민트초코 / 미드나잇(네이비 + 골드). 타일에 그 테마의 한/영 배지가 크게 그려져 질감을 비교할 수 있음. 고르면 배지 색도 그 테마 기본색으로 바뀌고, 그 뒤에 따로 바꿀 수 있음 |
| | 배지 모양 | 실제로 그린 타일에서 고름. "기본" 줄: 사각 / 둥근(기본) / 점 / 밑줄 / 점, 바뀔 때 1.5초 글자. "캐릭터" 줄: 고양이 / 강아지 / 하트 / 구름 / 별 (안에 글자가 들어감). 창이 좁으면 타일이 다음 줄로 넘어감. 트레이 메뉴의 "모양" 에서도 그림을 보고 고를 수 있음 |
| | 위치 | 타일에서 고름: 커서 오른쪽 위(기본) / 오른쪽 아래 / 왼쪽 위 / 왼쪽 아래 / 위 / 아래. "위"·"아래"는 커서 바로 위·아래 가운데. 위쪽이 다음 줄 글자를 덜 가리고, 자리가 없으면 반대쪽으로. 밑줄 모양은 늘 커서 바로 아래라 이 항목이 꺼짐 |
| | 크기 | 슬라이더 50~300 %. 모니터 DPI 배율에 추가로 곱해짐 |
| | 가로·세로 길이 | 가로·세로 슬라이더 50~200 %(기본 100 % = 권장값, "권장값" 단추로 되돌림). 크기와 따로 몸통의 가로나 세로만 늘이거나 줄임: 둥근·사각 배지는 높이 20px·글자 좌우 여백 7px, 점은 지름 9px, 밑줄은 16×3px 가 100 %. 줄이면 글자도 작은 쪽 비율로 작아지고, Caps Lock·Shift·겹쳐 쓰기 표시는 크기 그대로. 모양 고르기 타일·트레이 메뉴 그림은 늘 기본 비율 |
| | 불투명도 | 슬라이더 30~100 %. 낮출수록 배지 배경이 비쳐 보임. 글자는 항상 또렷하게 유지 |
| | 한글/영문 배지 색 | 원형 색 견본(고른 테마에 맞춘 11개, 클래식은 Windows 강조색). 마지막 견본은 사용자 지정(색 대화상자). 글자색은 고른 색의 밝기에 맞춰 자동(클래식은 흰/검, 다른 테마는 배지 색을 진하게 만든 색으로 대비 4.5:1 이상) |
| 표시 | 배지 표시 방식 | 그림과 한 줄 설명이 있는 타일 셋에서 고름: **늘 보이기**(기본) / **타이핑 중에는 옅게**: 글자를 치는 동안(커서가 움직이는 동안) 배지를 옅게, 0.8초 멈추면 다시 또렷하게. 한/영을 바꾼 직후 2초는 타이핑 중이어도 또렷함 / **한/영이 바뀔 때만 잠깐**: 한/영·Caps Lock·겹쳐 쓰기가 바뀌거나 다른 입력칸·창으로 옮겼을 때 2초 보이고 사라짐. 배지가 옆 글자를 가리는 게 신경 쓰일 때. 트레이 아이콘은 어느 쪽이든 늘 상태 표시 |
| | 애니메이션 효과 | 나타날 때 0.15초 페이드인, 한/영이 바뀔 때 0.26초 동안 살짝 커졌다 돌아옴. Windows 접근성의 "애니메이션 효과" 가 꺼져 있으면 생략 |
| | 특수 키 표시 | 아래 네 항목(Caps Lock · Shift 누름 · 그 하위의 누르는 즉시 · Insert)을 한 카드에 묶음. 카드 맨 위 요약 줄에 지금 켜진 표시와 그 기호(\▁ Caps Lock · ▲ Shift · ■ Insert\), ⌄ 를 펼치면 기호마다 자세한 설명 |
| | Caps Lock 표시 | 배지 글자로 대소문자를 구별: 한글 `한` → Caps Lock 켜짐 `꺆`(한글 배지의 "대문자" 모양. 쌍자음처럼 Shift 로 치는 글자), 영문 `a` → 켜짐 `A`. 켜져 있으면 글자 아래 밑줄(`▁`)도. 글자가 없는 점·밑줄 모양은 점(밑줄) 아래 가운데에 같은 밑줄. 트레이 아이콘은 항상 `한`/`A`. 끄면 항상 `한`/`A` (기본 켜짐) |
| | Shift 누름 표시 | Shift 를 0.3초 이상 누르고 있는 동안 지금 입력될 글자를 보여 줌: `a` → `A`, `한` → `꺆`, 배지 왼쪽 아래 모서리에 `▲`. Caps Lock 이 켜진 채로 누르면 소문자가 입력되므로 `a`/`한` + 글자 아래 밑줄 + `▲`(두 표시는 자리가 달라 함께 보임). 점·밑줄 모양은 그 아래 왼쪽에 `▲`. 대문자 한 글자처럼 짧게 누르거나 Ctrl·Alt·Win 과 함께 누르면 그대로(아래 "누르는 즉시 표시" 를 켜면 짧게 눌러도 바뀜). 펄스 효과·트레이 아이콘 변화 없음. "Caps Lock 표시" 가 켜져 있어야 동작 (기본 켜짐) |
| | Shift 누르는 즉시 표시 | "Shift 누름 표시" 의 하위 옵션. 0.3초를 기다리지 않고 Shift 를 누르는 즉시(다음 갱신, 기본 0.1초 안) 보여 주고 떼면 돌아옴. 대문자 한 글자를 칠 때도 배지가 잠깐 바뀜. 두 갱신 사이에 눌렀다 뗀 아주 짧은 Shift 는 보이지 않을 수 있음. Ctrl·Alt·Win 과 함께 누르면 그대로 (기본 꺼짐) |
| | Insert(겹쳐 쓰기) 표시 | Insert 로 겹쳐 쓰기를 켠 창에서 작은 네모 `■`(블록 커서 모양): 글자 배지·캐릭터는 오른쪽 아래 모서리, 점·밑줄 모양은 그 아래 오른쪽. 겹쳐 쓰기는 앱마다 따로 기억하므로 Insert 를 누른 창에만 표시하고, 새로 연 창은 삽입 모드로 봄. Ctrl+Insert(복사)·Shift+Insert(붙여넣기)는 세지 않음. 트레이 툴팁·메뉴 상태 줄에 "· 겹쳐 쓰기". 다른 언어(`?`) 배지에도 표시 (기본 켜짐) |
| | 전체 화면 앱에서 숨김 | 게임·전체 화면 동영상처럼 모니터 전체를 덮는 창에서는 배지를 띄우지 않음 (기본 켜짐) |
| | 트레이 아이콘에도 상태 표시 | 끄면 트레이 아이콘은 항상 커서 모양 (기본 켜짐) |
| 일반 | 로그인 시 자동 시작 | 트레이 메뉴와 같은 설정. 켜고 끄는 즉시 반영 |
| | 일시 중지 단축키 | 기본 Ctrl+Alt+H. 입력칸을 클릭하고 원하는 조합을 누르면 바뀜(Ctrl·Alt·Win 중 하나 필수). 다른 프로그램과 겹치면 끌 수 있음 |
| | 업데이트 알림 | 하루 한 번 GitHub 에서 확인. 끄면 네트워크 접속이 전혀 없음 |
| | 언어 | 설정 창·트레이 메뉴·알림의 언어. 시스템 언어(자동, 기본) / 한국어 / English. 바꾸면 설정 창이 새 언어로 바로 다시 열리고 편집 중이던 값은 유지. 배지 글자(`한`/`A`)는 바뀌지 않음 |
| | 반응 속도 | 빠름(50ms) / 보통(100ms, 기본) / 절약(250ms). 한/영 상태를 다시 읽는 간격이라 빠를수록 CPU 를 조금 더 씀. settings.json 의 `PollIntervalMs` 에 50~1000 사이의 다른 값을 넣으면 "사용자 지정 (N ms)" 로 보임 |
| | 설정 백업 | **가져오기** / **내보내기**로 설정을 파일(`.json`)로 저장하거나 다른 PC 에서 불러옴. 가져온 설정은 설정 창에 채워지고, **확인**을 눌러야 저장됨 |
| | 기본값 복원 | 고른 테마는 그대로 두고 나머지를 기본값으로. [되돌리기]하면 원래대로 |
| 제외 앱 | 배지를 띄우지 않을 앱 | 입력칸 오른쪽 단추(Alt+↓)로 실행 중인 앱 목록을 펼쳐 고르거나, 이름을 직접 입력하고 Enter. `.exe` 생략 가능, 끝에 `*` 는 앞부분 일치. 예: `mstsc`, `Unreal*`. 앱마다 카드 한 장이고 [삭제]로 뺌. "자주 제외하는 앱" 칩(`mstsc` · `msrdc` · `vmconnect` · `vmware-vmx` · `VirtualBoxVM`)을 누르면 바로 넣음(넣은 것은 칩에서 빠짐) |
| 배지가 안 뜬 앱 | 배지가 안 뜬 앱 찾기 | 입력하는 중(스페이스·백스페이스를 누르고 있거나 같은 창에서 한/영이 바뀜)인데 배지가 안 보이면 그 앱(실행 파일 이름)과 까닭을 적어 둠. 까닭: **관리자 권한으로 실행된 앱** / **커서 위치를 알려 주지 않는 앱** / **응답이 늦은 앱** / **한/영 상태를 읽지 못한 앱** / **전체 화면이라 숨김**. 버튼·목록·웹 페이지 본문처럼 입력칸이 아닌 곳, 제외 앱, 작업 표시줄·시작 메뉴는 세지 않고, 3번 이상 놓친 앱만 올림. 앱마다 카드 한 장(까닭 · 한 번도 안 뜸/일부 입력칸에서 안 뜸 · 마지막 시각), ⌄ 로 펼치면 까닭과 해결 방법, [무시]로 이번 실행 동안 빼 둠. [복사]는 이슈에 붙여 넣을 보고서(앱 이름·까닭·창 클래스 이름·UI Automation 컨트롤 종류. 창 제목과 입력한 글은 없음), [모두 지우기]. 페이지를 열어 두면 1초마다 새로 고침. 메모리에만 두고 저장하지 않으며, 끄면 목록도 지움 (기본 켜짐) |
| 실험 기능 | 커서 소나 | 단축키(기본 Ctrl+Alt+J, 바꿀 수 있음)를 누르면 원 두 개가 커서 자리로 좁혀 들고 커서를 감싸는 윤곽이 잠깐 켜짐. 원의 색은 지금 한/영 배지 색(밝은 색이면 진한 테두리, 아니면 흰 테두리)이고 [보기]로 미리 볼 수 있음. 배지를 일시 중지한 동안에도 동작. 커서를 못 찾으면 마우스 포인터 옆 말풍선. 하위 옵션 **창을 바꾸면 저절로**(기본 켜짐): Alt+Tab 처럼 키보드로 창을 바꾸면 한 번 재생하고, 마우스로 고르면 재생하지 않음 (기본 꺼짐) |
| | 모든 프로그램에서 한/영 유지 | 한/영 키로 고른 모드를 기억했다가, 다른 프로그램으로 가서 입력칸이 잡히면 같은 모드로 맞춤(배지가 한 번 커짐). Windows 는 한/영을 프로그램마다 따로 기억하는데("각 앱 창에 대해 다른 입력 방법" 을 꺼도 그렇다), 그 차이를 없앰. 그 프로그램에서 한/영 키를 누르면 새로 기억. Xshell 처럼 창이 앞으로 올 때 스스로 영문으로 바꾸는 프로그램은 들어온 뒤 1초 동안 바뀐 것을 기억하지 않고 되돌림. 이 1초 안에도 한/영 키를 누른 것은 사용자 선택으로 기억함(빠르게 거듭 누르면 마지막에 고른 모드). 먼저 IME 에 요청하고, 그대로면 한/영 키를 한 번 보냄(Windows Terminal 은 처음부터 한/영 키). IME 에는 한/영만 바꿔 달라고 하고 문자 너비(반자/전자) 같은 다른 설정은 건드리지 않음. 아직 한/영 키를 누르지 않은 카카오톡·Windows Terminal 입력칸처럼 한/영을 정확히 알 수 없는 동안은 건드리지 않음. 비밀번호 칸은 한글로 바꾸지 않고, 제외 앱·다른 언어·관리자 권한 앱은 그대로 (기본 꺼짐) |
| | 선택 영역 덮어쓰기 표시 | 선택한 글이 있어 다음 글자가 그 글을 지우는 입력칸에서는 배지 테두리가 흰·검 점선(그림판의 선택 영역 모양). 밑줄 모양은 막대가 조금 굵어지고 빗금. 메모장·카카오톡 같은 기본 입력칸, Notepad++, 크롬·엣지·VS Code 에서 동작 (기본 꺼짐) |
| | 비밀번호 칸 경고 | 비밀번호 칸에 들어갔을 때 한글 입력이거나 Caps Lock 이 켜져 있으면 커서 옆 주의 말풍선, 배지가 한 번 살짝 커짐. [보기]로 말풍선을 미리 볼 수 있음. 머무는 동안 바뀌면 다시 알리고, 영문으로 바꾸고 Caps Lock 을 끄면 사라짐. 비밀번호 칸을 벗어나면(다른 칸·창, 입력칸 밖) 바로 사라짐 (기본 꺼짐) |
| | 포커스 뺏김 경고 | 글자를 치는 도중 다른 창이 스스로 앞으로 나와 입력이 그리로 가기 시작하면, 쓰던 자리에 "입력이 다른 창으로 가고 있어요" 말풍선(앞으로 나온 앱 이름과 함께, 같은 앱이면 "○○ 의 다른 창"). 앞으로 나온 창이 쓰던 자리를 덮었으면 그 창을 가리지 않게 바깥 가장자리에 띄움. [보기]로 말풍선을 미리 볼 수 있음. 마우스나 Alt·Win·Ctrl 로 바꾼 것, 쓰던 창을 닫아(Enter·Esc 등) 다른 창이 앞으로 온 것은 알리지 않음. 다른 창으로 옮기거나(Alt+Tab 으로 돌아가는 등) 마우스를 누르면 바로 사라짐. 키 내용은 읽지 않고 Windows 의 마지막 입력 시각만 봄 (기본 꺼짐) |
| | 경고 말풍선 크기 | 비밀번호 칸·포커스 뺏김 경고와 소나 안내 말풍선의 크기. **자동**(기본)은 배지 크기와 Windows 텍스트 크기 중 큰 쪽을 따르고, 70%·80%·90%·100%·115%·130%·150% 를 고르면 배지 크기와 상관없이 모니터 배율에 그 비율만 곱함. 바꾼 뒤 [보기]로 바로 확인. 자세한 내용은 [docs/callout-size.md](docs/callout-size.md) |
| 정보 | | 버전, 새 버전 확인(마지막 확인 시각), 릴리스·저장소 링크, 설정·로그 폴더 열기, 진단 정보 복사(찾은 "배지가 안 뜬 앱" 도 한 줄로), 배지가 안 뜬 앱 보기, 시작 안내 다시 보기 |

Alt 를 누르면 항목마다 단축키 글자가 나타나고, Alt+글자로 지금 페이지의 그 항목으로 바로 갑니다(토글은 바로 켜고 끔).
카드 설명은 한 줄로 두었고, 더 자세한 설명이 있는 카드는 오른쪽 끝 **⌄**(자세히)나 제목 줄을 누르면 펼쳐집니다(Tab 으로 가서 Enter·Space 도 됨).

설정을 바꾸면 창 밖의 실제 배지에 **바로** 반영되고 **바로 저장**됩니다(Windows 11 설정 앱과 같음). [닫기]·X·Esc 는 그대로 닫고,
**되돌리기**를 누르면 이 창을 열었을 때의 설정(자동 시작 포함)으로 돌아갑니다. 트레이 메뉴에서 바꾼 값도 열려 있는 설정 창에 바로 보입니다.
설정 창은 Windows 의 밝게/어둡게 앱 모드를 따릅니다.

설정은 `%APPDATA%\ImeBadge\settings.json` 에 저장됩니다. 0.x 버전이 exe 옆에 남긴 `imebadge.settings.json` 은 첫 실행 때 자동으로 옮겨 옵니다.

### 문제가 생기면

- 트레이 아이콘 우클릭 → 정보 → **로그 폴더 열기**. `errors.log` 에 오류가 기록됩니다.
- 정보 페이지의 **진단 정보 복사**를 누르면 Windows·.NET 버전, DPI, 테마, 현재 설정 요약이 클립보드에 복사됩니다. 이슈에 붙여 넣어 주세요.
- 특정 앱에서 배지가 안 뜨면 먼저 그 앱에서 몇 단어 입력해 본 뒤 설정 창 → **배지가 안 뜬 앱** 을 보세요. 왜 안 뜨는지(관리자 권한으로
  실행된 앱, 커서 위치를 알려 주지 않는 앱 등)와 해결 방법이 나오고, [복사]로 이슈에 붙여 넣을 보고서를 만들 수 있습니다.
- 특정 앱에서 배지가 안 뜨거나 위치가 틀리면 프로그램을 종료한 뒤 `ImeBadge.exe --debug` 로 실행하고 다시 시도하세요.
  `imebadge.log` 에 활성 창·caret 탐색 경로·IME 원시 값이 남습니다.
- [이슈](https://github.com/kimch0627/windows-ime-badge/issues)에 로그와 함께 올려 주세요. 템플릿이 준비되어 있습니다.

## 개발자를 위한 상세 설명

### 빌드와 실행

```powershell
winget install Microsoft.DotNet.SDK.8        # global.json 이 SDK 8.0.x 를 고정
dotnet build ImeBadge.sln                    # 전체 빌드 (경고 = 오류)
dotnet test                                  # Core 단위 테스트 (Windows 없이도 돌아감)
dotnet run --project src/ImeBadge            # 실행
dotnet run --project src/ImeBadge -- --debug # 디버그 로그 켜고 실행
dotnet run --project src/ImeBadge -- --render-sheet sheet.png   # 모든 테마·모양의 배지와 실험 기능 그림(소나·말풍선·선택 영역)을 한 장의 PNG 로(창 없이)
dotnet run --project src/ImeBadge -- --render-hero hero.png     # README 소개 그림(docs/images/hero.png)
dotnet run --project src/ImeBadge -- --render-settings pages     # 설정 창 페이지마다 PNG(화면 밖에 그림, 기본 설정·저장 안 함). 개발 빌드는 IMEBADGE_THEME=light|dark, --lang en, --set ShowSelection=true
```

배지 렌더러는 GDI+(Windows 전용)라 Linux 에서 도는 단위 테스트로는 모습을 확인할 수 없습니다. 그래서 CI 가 Windows 러너에서
`--render-sheet` 로 그림을 그려 브랜치의 롤링 사전 릴리스(`dev-<브랜치>`, main 은 `latest`)에 `badge-sheet.png` 로 붙입니다.
README 소개 그림도 같은 방식으로 `--render-hero` 가 그려 `hero.png` 로 붙습니다. 배지 모습을 바꾸면 그 파일을 받아
`docs/images/hero.png` 를 바꿔 주세요(글꼴이 있는 Windows 에서 그린 그림이어야 합니다).

배포용 exe·설치 프로그램 만들기, 코드 서명, winget/Store 등록은 [docs/release.md](docs/release.md) 를 보세요.
릴리스 전 수동 확인 목록은 [docs/test-matrix.md](docs/test-matrix.md) 입니다.

### 구조

```
src/ImeBadge.Core/      순수 로직. WinForms·Win32 의존 없음 → Linux 에서도 컴파일·테스트
  AppInfo.cs            제품 이름·URL 상수, AppPaths(설정·로그 폴더)
  Settings.cs           설정 모델, JSON source generator, SettingsStore(읽기·쓰기·이관), ColorHex
  BadgeLayout.cs        caret 과 배지 크기로 배지 위치를 계산
  ProcessFilter.cs      제외 앱 목록 매칭
  MissedApps.cs         배지가 안 뜬 앱 찾기: 까닭(MissReason), 입력칸일 수 있는 UI Automation 컨트롤 종류(InputSurface), 앱마다 1초 단위로 세어 목록 만들기(MissedAppTracker)
  Hotkey.cs             "Ctrl+Alt+H" ↔ (보조키, 가상 키) 변환·검증
  ShiftHold.cs          Shift 를 떼지 않고 300 ms 이상 누르고 있는지 판정 (배지의 ▲ 표시)
  InsertToggle.cs       Insert 토글 비트가 바뀐 순간을 활성 창마다 세어 겹쳐 쓰기 상태를 추적 (배지의 ■ 표시)
  Sonar.cs              실험 기능 커서 소나의 움직임(시각별 원의 반지름·짙기, 끝의 윤곽, 애니메이션 없이 보일 멈춘 한 장)
  CalloutLayout.cs      커서 옆 말풍선 위치 계산(배지 반대쪽, 꼬리가 커서를 가리킴, 화면 끝에서 뒤집기)
  CalloutStyle.cs       커서 옆 말풍선의 색(문서 바탕과 3:1 테두리, 7:1 이상 글자, 색 띠)과 정수 px 글자 크기
  CalloutText.cs        커서 옆 말풍선 설명의 띄어쓰기 단위 줄바꿈, 경고에 넣을 앱 이름 줄이기("Xshell: …" → "Xshell")
  FocusStealGuard.cs    실험 기능 포커스 뺏김 경고 판정(직전 타이핑, 사용자가 바꾸지 않음, 바뀐 뒤에도 입력이 이어짐)
  BlockCursor.cs        herdr 커서 찾기: 캡처한 창 이미지에서 한 칸 크기의 블록 커서(진행 막대 칸 표시)·한글 조합 밑줄 찾기
  CursorTracker.cs      herdr 커서 찾기: 이어 찍은 캡처에서 깜빡이거나 옮겨 간 칸으로 커서를 확인하고 따라가기
  PasswordGuard.cs      실험 기능 비밀번호 칸 경고 판정(들어올 때·위험이 바뀔 때만 알리고, 없어지면 내림)
  ImeModeKeeper.cs      실험 기능 한/영 유지 판정(유지할 모드, 다른 창에서 바꿀 때, 사용자가 한/영 키로 고른 것 알아채기)
  KeyPressWatch.cs      한/영 키를 사용자가 눌렀는지 폴링으로 알아채기(토글 비트·눌림, 이 프로그램이 보낸 키는 뺌. 한/영 유지)
  KoreanIme.cs          TSF 로만 IME 를 쓰는 앱 목록, IMM 변환 모드가 한국어 IME 의 값인지(0xFFFF 같은 값 거르기), 한글 비트만 바꾼 변환 모드, 한/영 키 스캔 코드
  DeadlineWorker.cs     오래 걸릴 수 있는 일을 전용 스레드에서 돌리고 정해진 시간까지만 기다리기 (caret 찾기가 UI 를 멈추지 않게)
  SelectionCaret.cs     글을 선택한 동안 RichEdit 이 주는 넓은 caret 을 선택 끝 글자의 줄에 맞춘 1px 커서로 바로잡기
  VersionInfo.cs        "v1.2.3" 비교 (업데이트 확인)
  UpdatePackage.cs      릴리스 첨부 파일 중 내 설치 형태에 맞는 것 고르기 + SHA256SUMS.txt 해석 (자동 업그레이드)
  Strings.cs            UI 문구 테이블(한국어·영어)과 언어 선택. resx 대신 코드 사전이라 트리밍·단일 파일에 영향이 없고 키 일치를 테스트로 검사
  Log.cs                디버그 로그·오류 로그, 1 MB 회전
src/ImeBadge/           Windows 앱
  Native/Native.cs      Win32 P/Invoke 와 상수
  Native/Uia.cs         COM UI Automation 인터페이스 선언 (vtable 순서 고정)
  Native/Tsf.cs         TSF(msctf) 전역 compartment 로 한/영 상태 읽기 (IMM32 의 대체 경로)
  Ime/UiaCaret.cs       UIA 로 caret 찾기 (Chrome/Electron/UWP)
  Ime/EditSelectionCaret.cs  표준 입력칸(Edit·RichEdit)에서 글을 선택한 동안 선택 시작·끝 글자 위치를 물어 caret 바로잡기
  Ime/A11yCaret.cs      UIA·MSAA caret 찾기를 UI 스레드 밖(DeadlineWorker)에서 하고 최대 0.4초만 기다리기
  Ime/ScreenCaret.cs    herdr 커서 찾기: herdr 창만 PrintWindow 로 캡처해 BlockCursor 로 커서 찾기(작업 스레드, 최대 0.15초)
  Ime/FocusFacts.cs     실험 기능이 쓰는 포커스된 입력칸 정보(비밀번호 칸·선택 영역)를 caret 을 찾은 경로마다 만들기
  Ime/ImeWriter.cs      실험 기능 한/영 유지: 다른 프로그램의 한/영 바꾸기(IME 에 WM_IME_CONTROL 요청, 안 되면 한/영 키 한 번)
  Ime/ImeReader.cs      활성 창의 caret + 한/영 상태를 Snapshot 으로
  Render/BadgeRenderer.cs  GDI+ 로 투명 비트맵 그리기
  Render/OverlayRenderer.cs  실험 기능 그림: 커서 소나의 한 장면, 커서 옆 말풍선(정보·주의)
  App/BadgeForm.cs      레이어드 창 + 타이머·이벤트 훅 + 트레이 메뉴 + 단축키 + 업데이트 알림
  App/CaretOverlays.cs  소나·말풍선을 띄우는 클릭 통과 레이어드 창과 재생기(SonarPlayer, CalloutPlayer)
  App/SettingsForm.cs   설정 창: 페이지(모양·표시·일반·제외 앱·배지가 안 뜬 앱·실험 기능·정보) 구성, 편집·취소, 미리보기
  App/SettingsControls.cs  설정 창 뼈대: 탐색 목록, 설정 카드, 카드를 쌓는 페이지, 페이지 제목, 버튼 줄, 고르기 상자, 입력칸 틀
  App/AboutInfo.cs      정보 페이지·트레이 메뉴·오류 대화상자가 함께 쓰는 웹 페이지·폴더 열기와 진단 정보
  App/Autostart.cs      HKCU Run 키
  App/SingleInstance.cs 뮤텍스 + 창 메시지로 중복 실행 방지
  App/CrashHandler.cs   잡히지 않은 예외 → errors.log, 반복되면 안내 후 종료
  App/UpdateChecker.cs  GitHub Releases latest 조회 + 릴리스 파일 내려받기(SHA-256 동시 계산)
  App/Updater.cs        자동 업그레이드 적용: 설치본은 /SILENT 재설치, 무설치 exe 는 제자리 교체(--apply-update)
  App/UpdateProgressForm.cs  내려받기·적용 진행 창(진행 막대)
  App/Icons.cs          포함 아이콘 로드
  App/TrayIcons.cs      상태별 트레이 아이콘("한"/"A"/일시 중지)을 GDI+ 로 그려 캐시
  App/Dialogs.cs        대화상자: 테마를 입힌 ThemedDialog → (고대비·실패 시) TaskDialog → MessageBox
App/ThemedDialog.cs   설정 창 테마를 입힌 대화상자(아이콘·제목·본문·명령 링크·자세히 펼침)
App/TopmostRaiser.cs  배지·말풍선·소나 창을 최상위 활성 창 위로 올리기(안 되면 입력 큐를 잠깐 빌림, 안전장치 포함)
  App/Labels.cs         트레이 메뉴·설정 창이 함께 쓰는 문구·프리셋
  App/Theme.cs          밝게/어둡게 테마 감지·적용(디자인 토큰), 아이콘 글꼴, 평면 메뉴 렌더러, 메뉴 글리프 아이콘
  App/Controls.cs       직접 그리는 컨트롤: 토글 스위치, 강조색 슬라이더, 기본/보조 버튼, 타일 선택기, 색 견본 팔레트
  Assets/*.ico          tools/make_icons.py 로 생성. 언어 중립 도형(커서 + 배지)이라 다른 언어 IME 를 지원해도 그대로 쓴다.
                        16·20·24px 는 외곽선을 빼고 획을 굵게 한 단순화 도형(Windows 아이콘 지침)
tests/ImeBadge.Core.Tests/  xUnit
installer/ImeBadge.iss  Inno Setup 스크립트
```

비유하면 Core 는 "계산기", 앱은 "계산기를 들고 Windows 에 물어보고 그리는 손"입니다. 손은 Windows 에서만 시험할 수 있지만
계산기는 어디서나 시험할 수 있어서, 위치 계산·설정 이관·버전 비교 같은 실수는 CI 가 먼저 잡습니다.

### 한/영 판정: 핵심 함정

한국어 IME에는 두 가지 상태가 따로 있습니다.

| 상태 | 뜻 | 한/영 키를 누르면 |
|---|---|---|
| 열림(open status, `IMC_GETOPENSTATUS`) | IME가 켜져 있는가 | **안 바뀜**. 한 번 한글을 쓰면 계속 1 |
| 변환 모드(conversion mode, `IMC_GETCONVERSIONMODE`) | 비트 0(`IME_CMODE_HANGUL`)이 한글 입력 여부 | **이 비트가 뒤집힘** |

그래서 "열림 = 한글"로 판정하면 IME가 처음 켜질 때 한 번만 바뀌고 그 뒤로는 영원히
`한`에 묶입니다. 올바른 판정은 다음과 같습니다.

```
열림 == 0            → 영문 (이 창에서 아직 한글을 안 씀)
열림 == 1 → 변환 모드 & 0x01 → 1이면 한글, 0이면 영문
```

이 순서는 Windows 11용 한/영 표시기 오픈소스(KoEnVue, IMEIndicatorClockW)의 한국어
판정 코드와 같습니다.

### 상태를 읽는 순서 (`ImeReader.Read`)

1. `GetForegroundWindow()` → `GetWindowThreadProcessId()`로 활성 창의 **thread ID** 와 **process ID** 를 얻습니다.
   활성 창이 UWP 껍데기(`ApplicationFrameWindow`, ApplicationFrameHost.exe)이면 그 안의 `Windows.UI.Core.CoreWindow`
   자식 창(실제 앱 프로세스)을 대신 씁니다(`Native.UwpCoreWindow`). 액자가 아니라 그림에게 묻는 셈입니다.
2. 프로세스 이름이 제외 목록에 있거나(`ProcessFilter`), 창이 모니터 전체를 덮으면(`Native.IsFullscreen`) 여기서 끝. 배지를 숨깁니다.
3. **caret 위치** (세 경로. 모두 못 찾으면 배지를 띄우지 않습니다)
   - 1순위: `GetGUIThreadInfo(tid)`의 `hwndCaret`/`rcCaret` → `ClientToScreen()`. 메모장·Word 등
     Win32 caret을 만드는 앱.
     표준 입력칸은 글을 선택한 동안 caret 을 엉뚱하게 알리기도 합니다(RichEdit·카카오톡은 8px 넓이, 티톡은 한 줄 위). Edit·RichEdit 과
     이를 감싼 WinForms·Delphi(TEdit, T…RichEdit·T…Memo) 입력칸이면 `EM_GETSEL` 로 선택 시작·끝을, `EM_POSFROMCHAR` 로 그 글자의 위치를 물어
     caret 에 가까운 쪽의 줄로 옮기고, 넓이는 1px, 높이는 선택하기 전에 본 caret 높이로 바꿉니다(`Ime/EditSelectionCaret.cs`,
     `Core/SelectionCaret.cs`). 로그에 `caret:sel(...)`. 잰 값과 한계는 [docs/selection-caret-1.17.3.md](docs/selection-caret-1.17.3.md).
   - 2순위: 커서 창(`Ime/CursorWindow.cs`). 포커스 창에 이름이 `CURSOR` 인 자식 창이 있으면 그 사각형이 커서입니다.
     Xshell 8 은 터미널 뷰 안에 이 작은 창을 두고 커서를 따라 옮깁니다(한글 조합 중에는 두 칸 넓이). 창 관리자에게 이름으로
     묻기만 하므로 아주 싸고, 커서 한 칸 크기이고 포커스 창 안에 보일 때만 씁니다. 스크롤백을 올려 커서가 화면 밖으로 나가면
     Xshell 이 이 창을 숨기고(로그 `wnd:hidden`), 그때는 커서를 못 찾은 것으로 보고 배지를 숨깁니다.
   - 3순위: UI Automation. `IUIAutomation.GetFocusedElement()` → `IUIAutomationTextPattern.GetSelection()`.
     크롬 주소창처럼 "문서 처음~커서" 범위를 주는 컨트롤이 있어 시작점을 끝점으로 옮겨 커서 한 점으로 접습니다.
     그 사각형을 바로 앞 글자의 오른쪽 끝·바로 뒤 글자의 왼쪽 끝과 대조해 어느 한쪽과 맞닿아 있을 때만 씁니다(`Core/TextCaret.cs`).
     크롬 주소창(Chrome 154)은 커서가 어디에 있든 입력칸 맨 앞을 주기 때문입니다. 맞지 않거나 비었으면 앞 글자의 오른쪽 끝,
     그것도 없으면 뒤 글자의 왼쪽을 씁니다. 로그에는 `uia:text(...)`, 버린 값이 있으면 `uia:caret-off(...) uia:text-prev(...)` 가 남습니다.
     어떤 Chrome 프로필은 글자 사각형까지 입력칸 맨 앞의 1px 막대로 줘서 대조가 의미 없습니다. 넓이 1px 이하인 글자 사각형은 믿지 않고,
     대조하지 못했으면(로그 `uia:text?(...)`) 아래의 MSAA 가상 caret 으로 바꿉니다(`caret:acc(...)`). 없으면 UI Automation 의 값을 씁니다.
     Chrome/Edge/Electron(VS Code) 같은 앱용. TextPattern이 없으면 Edit/ComboBox 컨트롤의 왼쪽 아래 모서리를 근사 위치로 잡고
     (높이 0), 포커스 창의 MSAA 가상 caret(`OBJID_CARET`)이 있으면 그 위치로 바꿉니다(`caret:acc(...)`).
     읽기 전용이라고 밝힌 요소에는 배지를 띄우지 않습니다.
     UI Automation·MSAA 호출은 대상 앱의 UI 스레드가 답해야 끝나므로, 앱이 바쁘면 호출 하나가 UIA 기본 제한(20초)까지 걸리고
     한 번 찾는 데 여러 번 불러 몇 분이 될 수 있습니다. 그래서 이 두 경로는 전용 작업 스레드(MTA)에서 돌리고 UI 스레드는
     0.4초까지만(메시지를 펌프하지 않고) 기다립니다(`Ime/A11yCaret.cs`, `Core/DeadlineWorker.cs`). 넘기면 1초 안에 같은 입력칸에서
     찾은 caret 을 그대로 쓰거나 이번에는 caret 없음으로 넘어가고(로그 `a11y:timeout`), 그 일이 끝날 때까지 새로 묻지 않습니다
     (`a11y:busy`). 3초 넘게 묶인 작업 스레드는 버리고 새로 만듭니다. 2초 넘게 걸린 찾기와 1초 넘게 걸린 폴링은 `--debug` 가
     아니어도 오류 로그(`errors.log`)에 `WARN` 으로 남습니다.
   - herdr-app(`Zed::Window`)은 셋 다 내놓지 않아([herdrdev/herdr-app#1752](https://github.com/herdrdev/herdr-app/issues/1752)) 그 창을
     캡처해 그려진 블록 커서를 찾습니다(`Ime/ScreenCaret.cs`). 작업 스레드에서 `PrintWindow(PW_CLIENTONLY | PW_RENDERFULLCONTENT)` 로
     그 창만 캡처하고(위에 뜬 배지·다른 창은 담기지 않음, 150ms 까지만 기다림), `BlockCursor.Scan` 이 칸 크기의 꽉 찬 사각형을 모두
     찾습니다. 바로 옆 세로줄이 다른 한 가지 색으로 채워진 것은 진행 막대의 채운 칸(`Bar`)으로 표시합니다. `CursorTracker` 가 최근
     3초 캡처를 이어 보며 깜빡인(같은 자리에서 꺼졌다 켜진) 칸이나 옮겨 간(사라지고 같은 색·크기로 다른 자리에 나타난) 칸을 커서로
     확인하고 그 색으로 따라갑니다. 옮겨 간 칸은 앞 캡처 뒤에 키를 눌렀을 때만 셉니다(마지막 입력 시각이 바뀌었는데 마우스가
     그대로면 키 입력으로 봄). 그래서 저절로 움직이는 스피너·애니메이션은 커서로 확인되지 않습니다. 기록은 창마다 두어 다른 앱에 갔다
     와도 확인된 커서를 이어 씁니다. 커서가 꺼진 동안은 1.2초 그 자리를 지킵니다. 확인 전에 막대 아닌 후보가 한 가지 색뿐이면 그것을,
     색이 여럿이면 고르지 않습니다. 블록 커서가 없으면 `FindPreedit` 이 지난 커서 줄의 한글 조합 밑줄을 찾습니다.
     못 찾거나 고르지 못하면 창 왼쪽 아래에 배지를 둡니다. 디버그 로그 `caret:screen-<까닭>(...)`(확인된 커서면 `+`)·
     `caret:screen-preedit(...)`·`screen:none(...)`.
   - 셋 다 못 찾으면 배지를 띄우지 않습니다. 작업 표시줄·버튼처럼 글자를 입력하지 않는 곳에 배지가 뜨지 않게 하기 위해서입니다.
     한/영 상태는 트레이 아이콘이 계속 보여 줍니다.
4. `GetKeyboardLayout(tid)`의 하위 16비트가 `0x0412`(ko-KR)가 아니면 `OtherLang`(`?` 표시)입니다.
5. **한/영 상태** (두 경로)
   - IMM32: `ImmGetDefaultIMEWnd(hwndFocus)`(hwndFocus가 0이면 최상위 창)에
     `WM_IME_CONTROL`로 열림 상태와 변환 모드를 순서대로 묻습니다. `SendMessageTimeout(100ms)`로
     응답 없는 앱 때문에 멈추지 않게 합니다.
   - TSF 전역 compartment (`Native/Tsf.cs`): `ITfThreadMgr.GetGlobalCompartment()` 에서
     `GUID_COMPARTMENT_KEYBOARD_INPUTMODE_CONVERSION`(변환 모드)과 `..._OPENCLOSE`(열림)를 읽습니다. Windows 8 이후의
     Microsoft IME 가 언어 표시기용으로 유지하는 값이라, IMM32 가 답하지 못하는 앱(IME 창 없음·응답 없음)의 대체 경로입니다.
     UWP 와 Windows Terminal 처럼 IMM32 가 틀리게 답하는 것으로 알려진 앱에서는 이 경로를 먼저 읽습니다.
     TSF 초기화·읽기가 3회 실패하면 그 뒤로는 시도하지 않습니다.
6. **Caps Lock**: 한글·영문 모드에서 `GetKeyState(VK_CAPITAL)` 의 토글 비트를 봅니다(Caps Lock 이 켜지면 한글 모드에서도 영문 대문자가 입력되므로).
7. **Shift 누름**: 폴링마다 `GetAsyncKeyState(VK_SHIFT)` 의 최상위 비트(실제 눌림)를 보고, Ctrl·Alt·Win 이 함께 눌려 있으면 단축키로 보고 뺍니다.
   떼지 않고 300 ms 이상 눌려 있으면(`ShiftHold`, Core) 배지에 반영합니다. 설정 "누르는 즉시 표시"(`ShowShiftImmediately`)를 켜면
   기다리지 않고 누른 것이 보이는 첫 폴링부터 반영합니다. `GetKeyState` 는 우리 스레드의 입력 큐 기준이라
   다른 앱에서 누른 키를 보지 못하므로 쓰지 않습니다. 키보드 훅(`WH_KEYBOARD_LL`)은 쓰지 않으므로 반영은 폴링 주기만큼(기본 100 ms) 늦을 수 있습니다.
8. **Insert(겹쳐 쓰기)**: 폴링마다 `GetKeyState(VK_INSERT)` 의 토글 비트를 봅니다(Caps Lock 처럼 다른 앱에서 누른 것도 보입니다).
   이 비트를 그대로 보여 주지 않는 이유는 둘입니다. 겹쳐 쓰기는 Windows 가 아니라 **앱마다 따로** 기억하고 앱은 늘 삽입 모드로
   시작하는데, 토글 비트는 하나뿐이라 한 앱에서 켜면 모든 앱에서 켜진 것으로 보입니다. 또 Ctrl+Insert(복사)·Shift+Insert(붙여넣기)도
   비트를 바꿉니다. 그래서 `InsertToggle`(Core)이 비트가 바뀐 순간만 세어 **그때 활성인 창**의 상태를 뒤집고(두 폴링 사이에 두 번 누르면
   비트가 그대로라 뒤집지 않는데 앱도 제자리라 맞음), 지금이나 직전 폴링에 Ctrl·Shift·Alt·Win 이 눌려 있었으면 단축키로 보고 세지 않습니다.
   닫힌 창은 활성 창이 바뀔 때 잊습니다(HWND 재사용 대비). 알려진 한계: 브라우저처럼 Insert 로 겹쳐 쓰기를 하지 않는 앱에서 눌러도
   표시가 생기고(한 번 더 누르면 사라짐), 보조키를 폴링 간격보다 짧게 누른 아주 빠른 Ctrl/Shift+Insert 는 놓칠 수 있습니다.
   cmd 처럼 줄마다 삽입 모드로 돌아가는 앱도 있습니다.
9. **특수 키 표시의 자리**: 기호마다 자리가 정해져 있습니다. 글자 배지·캐릭터는 `▲`(Shift) 왼쪽 아래 모서리, `▁`(Caps Lock) 글자 아래,
   `■`(겹쳐 쓰기) 오른쪽 아래 모서리. 글자가 없는 점·밑줄 모양은 몸통 아래 한 줄의 왼쪽·가운데·오른쪽 자리에 같은 순서로 그리고,
   없는 기호의 자리는 비워 둡니다. 이 줄은 점(밑줄)보다 넓어서 그림 둘레에 표시 자리(아래 `BadgeLayout.Tail`, 좌우 `BadgeLayout.Side`)를
   늘 비워 두고, 위치는 그 자리를 뺀 몸통으로 계산합니다. 그래서 표시가 생기거나 사라져도 점·밑줄이 움직이지 않고 1.13.0 과 같은 자리에 있습니다.

### 배지가 안 뜬 앱 찾기 (`MissedAppTracker`)

"배지가 안 뜬 앱 찾기" 가 켜져 있으면 `ImeReader.Read` 는 배지를 띄우지 못할 때 그 까닭을 `Snapshot.Miss` 에 적습니다.

| 까닭 | 판정 |
|---|---|
| `elevated` | 아래 까닭 중 하나인데 활성 창 프로세스가 관리자 권한(`TokenElevation`)이고 이 프로그램은 보통 권한. UIPI 가 UI Automation·`WM_IME_CONTROL` 을 막는다 |
| `noCaret` | caret 세 경로가 모두 실패. 단 UI Automation 이 읽기 전용이라고 하거나, 글 영역(TextPattern)인데 커서·선택이 아예 없거나(웹 페이지 본문), 글자를 받지 않는 컨트롤(버튼·체크 상자·목록 항목·메뉴 항목·탭·링크·글자 라벨 등, `InputSurface.MayTakeText`)이면 까닭 없음(배지가 없는 것이 맞다). Edit·Document·Pane·Custom·Window·Group 과 모름(0)은 직접 글자를 그리는 입력칸일 수 있어 센다 |
| `slow` | UI Automation 이 0.4초 안에 답하지 않았고(`a11y:timeout`·`a11y:busy`) 1초 안에 같은 칸에서 찾은 caret 도 없음 |
| `imeUnknown` | caret 은 찾았지만 IMM·TSF 모두 한/영을 답하지 않음 |
| `fullscreen` | "전체 화면 앱에서는 숨김" 으로 숨겼고 그 창에 Win32 caret 이 있음. 게임·동영상에서 스페이스를 누른 것은 세지 않으려고, 전체 화면에는 UI Automation 을 묻지 않는다 |

`BadgeForm.TrackMissed` 는 폴링마다 **입력하는 순간**인지 봅니다. 스페이스·백스페이스가 Ctrl·Alt·Win 없이 눌려 있거나(`GetAsyncKeyState` 의 눌림 비트,
휠 스크롤로는 생기지 않음) 같은 활성 창에서 한/영이 바뀐 때입니다. 그 순간 배지가 보였으면 "보임", 안 보였고 까닭이 있으면 "안 보임" 을
`MissedAppTracker` 에 넘깁니다(작업 표시줄·시작 메뉴·Alt+Tab 같은 셸 화면과 이 프로그램의 창은 뺍니다). 트래커는 앱(실행 파일 이름)마다
1초에 한 번씩만 세어 폴링 간격과 상관없게 하고, 3번 이상 안 보인 앱만 목록에 올립니다. 보인 순간도 세므로 잘 뜨던 앱이 가끔 놓치면
"한 번도 안 뜸" 이 아니라 "일부 입력칸에서 안 뜸" 이 됩니다. 앱은 64개까지 기억하고(놓친 적 없는 앱부터, 그다음 오래전에 본 앱부터 잊음)
메모리에만 둡니다. 처음 목록에 오르면 `--debug` 로그에 `missed app: <이름> (<까닭>) fg='…' focus='…' uia=…` 가 남고, 읽기 줄에는 `miss:<까닭>` 이 붙습니다.

### 갱신 타이밍

- 폴링(polling) 기본 100 ms (`PollIntervalMs`). 배지가 2초 이상 숨겨져 있으면 3배(최소 300 ms)로 늘리고,
  화면이 잠기면(`SystemEvents.SessionSwitch`) 멈춥니다.
- `SetWinEventHook` 으로 IME 변경(`EVENT_OBJECT_IME_CHANGE`)·활성 창 변경(`EVENT_SYSTEM_FOREGROUND`)·
  포커스 변경(`EVENT_OBJECT_FOCUS`)을 받으면 타이머를 기다리지 않고 즉시 다시 읽습니다. 훅 델리게이트는 필드에 붙잡아 두어 GC 회수를 막습니다.
- **caret 이동**도 이벤트로 받습니다. `EVENT_OBJECT_LOCATIONCHANGE` 중 `idObject == OBJID_CARET` 인 것(Win32 caret 을 쓰는 앱,
  접근성이 켜진 Chrome/Electron)과 `EVENT_OBJECT_TEXTSELECTIONCHANGED`(UIA 텍스트 컨트롤)입니다. Xshell 처럼 커서 창을 옮기는 앱은
  caret 이벤트가 없으므로, 지난번에 찾은 커서 창의 창 위치 변경(`OBJID_WINDOW`)도 받습니다. 타이핑하면 글자마다 배지가
  즉시 따라오고, 폴링 주기는 이벤트가 없는 앱을 위한 안전망이 됩니다. `LOCATIONCHANGE` 는 마우스 포인터(`OBJID_CURSOR`)와
  모든 창의 이동에도 오므로 caret(과 커서 창) 것만 골라내고, 배지가 보이는 동안만 받으며, 15 ms 안에 몰린 이벤트는 건너뜁니다.
- 타이머 틱과 훅 콜백이 겹쳐도 `_polling` 가드로 한 번에 하나만 실행됩니다.

### 배지 창의 속성

배지는 **레이어드 창(layered window)** 입니다. `UpdateLayeredWindow`에 픽셀별 알파가 있는
32비트 비트맵(`Format32bppPArgb`, 미리 곱한 알파)을 올리므로 둥근 모서리와 부드러운 가장자리가
그대로 나옵니다. 비유하면 종이 스티커가 아니라 유리에 그린 그림입니다. 이 방식에서는
`Form.Opacity`나 `TransparencyKey`를 쓰면 안 됩니다(둘 다 다른 API로 창 전체 투명도를 바꾸어 충돌).
비트맵은 (상태, 모양, 배율, 불투명도, 색)이 바뀔 때만 다시 그리고, 위치만 바뀌면 `SetWindowPos`로 옮깁니다.
위치 계산은 `BadgeLayout.Compute`(Core) 이며 단위 테스트가 있습니다. 배지 아래의 옅은 그림자는 렌더러가 비트맵에
함께 그리므로(GDI+ 에는 흐림이 없어 굵고 옅은 선 + 채움 두 겹) 비트맵이 사방 `2·배율` px 만큼 큽니다.
진회색·네이비처럼 어두운 배지는 같은 여백 안에 옅은 흰 바깥 림을 둘러, VS Code·터미널 같은 어두운 편집기(#1E1E1E) 위에서도
윤곽이 3:1 대비로 보이게 합니다(`ColorHex.OuterRimAlpha`, 흰 문서 위에서는 보이지 않음). 거꾸로 금색·민트·파스텔처럼 밝은 배지는
같은 색조를 진하게 한 바깥 림을 둘러 흰 문서 위에서 3:1 로 보이게 합니다(`ColorHex.OuterShadeAlpha`, 어두운 편집기 위에서는 거의 보이지 않음).
한 배지에는 둘 중 하나만 생기고, 트레이 아이콘도 같은 기준으로 칸 안쪽에 1px 선을 긋습니다.

애니메이션은 별도의 16 ms 타이머가 마지막 판정 결과(`_lastSnapshot`)로 `Apply` 를 다시 부르는 방식입니다. IME 를 다시 읽지
않으니 UIA 호출이 늘지 않습니다. 페이드인은 `UpdateLayeredWindow` 의 `SourceConstantAlpha` 만 바꿔 같은 비트맵을 다시 올리고,
펄스는 배율에 `1 + 0.18·sin(πt)` 를 곱해 몇 프레임 다시 그립니다. 설정의 애니메이션 체크와 Windows 접근성의
"애니메이션 효과"(`SPI_GETCLIENTAREAANIMATION`)가 모두 켜져 있을 때만 동작합니다.

`CreateParams`에서 확장 스타일을 덧붙입니다.

| 스타일 | 효과 |
|---|---|
| `WS_EX_NOACTIVATE` + `ShowWithoutActivation` | 배지가 떠도 입력 중인 창의 포커스를 뺏지 않음 |
| `TopMost` + 필요할 때마다 `SetWindowPos(HWND_TOPMOST)` | FlowLauncher처럼 자기도 최상위인 창보다 위에 오도록, 배지가 보이기 시작할 때·활성 창이 바뀔 때·위치가 바뀔 때 다시 맨 위로 올림. 활성 창이 최상위 창이면 매 틱 z-order를 확인하고, 일반 `SetWindowPos`가 막히면 `AttachThreadInput`으로 활성 창 스레드의 권한을 잠깐 빌려 올림. 응답 없는 창(`IsHungAppWindow`)에는 붙지 않고, 같은 창에 3회 실패하면 포기 |
| `WS_EX_TRANSPARENT` + `WS_EX_LAYERED` | 배지를 클릭해도 아래 창으로 클릭이 통과 |
| `WS_EX_TOOLWINDOW` + `ShowInTaskbar=false` | 작업 표시줄과 Alt+Tab에 나타나지 않음 |
| `SetVisibleCore` override | 첫 판정 전에는 창을 보이지 않아 시작 시 깜빡임 방지 |

`ApplicationHighDpiMode=PerMonitorV2`(csproj)가 없으면 DPI 스케일링이 켜진 모니터에서
caret 좌표와 배지 위치가 어긋납니다.

### 실험 기능

설정 창 → 실험 기능의 다섯 가지는 모두 기본 꺼짐이고, 꺼져 있으면 대상 앱에 더 묻는 것이 없습니다(`Focus.QueryFor` 가 빈 질문을 만들고,
마우스·보조키도 읽지 않습니다). 켜면 caret 을 찾을 때 함께 묻습니다.

| 기능 | 어떻게 아는가 | 어디에 보이나 |
|---|---|---|
| 커서 소나 | 단축키(`RegisterHotKey`, ID 2)를 누르면 `ImeReader.Read` 로 caret 을 새로 읽는다. "창을 바꾸면 저절로" 는 `EVENT_SYSTEM_FOREGROUND` 때 직전 0.7초 안에 마우스를 쓰지 않았으면 예약하고, 1.5초 안에 새 창에서 caret(근사 위치 제외)을 찾으면 재생 | `SonarPlayer`: 클릭 통과 레이어드 창에 16ms 마다 `OverlayRenderer.Sonar` 한 장(0.8초). 애니메이션 효과를 끄면 멈춘 한 장 |
| 모든 프로그램에서 한/영 유지 | 폴링마다 읽은 한/영과 활성 창·포커스 창을 `ImeModeKeeper` 에 넘긴다. IMM 변환 모드에 한국어 IME 가 쓰지 않는 비트가 켜져 있으면(`0xFFFF`·`0xFBB`: 아직 한/영 키를 누르지 않은 카카오톡·Windows Terminal 입력칸, 막 띄운 직후) 모름으로 넘긴다. 그런 값은 바꿔도 실제 입력이 그대로라 배지만 바뀌기 때문이다. 처음 본 모드를 기억하고, 같은 칸(포커스 창)에서 기억과 같아진("맞춰진") 뒤에 바뀌면 사용자가 한/영 키를 누른 것으로 보고 새로 기억(비밀번호 칸에서 바꾼 것은 기억하지 않음). 포커스가 다른 칸으로 옮겨 가면 새 칸으로 보고(칸마다 IME 상태가 따로라 Xshell 처럼 입력칸 → 메인 창 → 입력칸으로 오가면 모드도 오간다), 창에 들어온 뒤 1초 안에 같은 칸에서 바뀐 것은 프로그램이 스스로 바꾼 것으로 보고 되돌린다. 단, 사용자가 한/영 키를 누른 것이 보이면(`KeyPressWatch`: 폴링마다 `GetKeyState(VK_HANGUL)` 의 토글 비트가 바뀌었거나 `GetAsyncKeyState(VK_HANGUL)` 의 눌림이 새로 보임. 키보드 훅은 쓰지 않고, 이 프로그램이 보낸 한/영 키는 뺀다) 그 뒤 0.5초 동안 읽힌 모드를 사용자 선택으로 기억하고 그동안은 바꾸지 않으며, 그 창에서는 1초 규칙을 더 쓰지 않는다. 토글 비트는 이 프로그램이 메시지를 처리한 뒤에야 따라와 키가 IME 변화보다 한 폴링 늦게 보일 수 있으므로, 1초 규칙으로 되돌리기 전에 0.1초 기다린다. 예전에는 들어오자마자 누른 한/영 키까지 되돌려 빠르게 거듭 눌러도 바뀌지 않았다. 읽지 못한 순간(모름)은 바뀐 것으로 세지 않는다. 입력칸이 잡혔는데 모드가 다르면 바꾼다: 1) 포커스 창의 기본 IME 창에 `WM_IME_CONTROL`(`IMC_SETOPENSTATUS`·`IMC_SETCONVERSIONMODE`). 변환 모드는 값 전체를 되쓰는 일이라 한글 비트만 바꾸고(`KoreanIme.SwitchedMode`), 그 순간 읽은 값이 한국어 IME 의 값이 아니면 쓰지 않는다(되쓰면 `0xFFFF` → `0xFBA` 처럼 전자·화상 키보드 비트가 실제로 켜진다). 닫혀 있던 IME 는 열고 한글 비트(`0x1`)만 쓴다(열면서 읽은 값을 되쓰자 전자가 따라온 적이 있다), 2) 0.3초 뒤에도 그대로거나 TSF 앱(Windows Terminal·UWP)이면 `SendInput` 으로 한/영 키(VK_HANGUL) 한 번(스캔 코드는 `MAPVK_VK_TO_VSC_EX` 로 받아 확장 키 플래그까지 실제 키와 같게). IME 요청은 칸마다·프로그램이 되돌릴 때마다 다시 하지만, 한/영 키는 뒤집기라 창마다 한 번만, 보조키를 누르고 있으면 미룸. 관리자 권한 창은 Windows(UIPI)가 막는다 | 바뀐 모드가 다음 갱신에 읽혀 배지 펄스. `--debug` 로그에 `keep mode: … via IME request / via Korean/English key`, 새로 기억하면 `keep mode: remember …`, 한/영 키를 누른 것이 보이면 `keep mode: Korean/English key pressed …`, 믿을 수 없는 값이라 바꾸지 않으면 `keep mode: wait …` / `keep mode: … skipped …` |
| 선택 영역 덮어쓰기 표시 | Win32 표준 입력칸 `EM_GETSEL` 로 시작·끝을 두 포인터에 받음(Windows 가 다른 프로세스·32/64비트 사이로 옮겨 줌. 반환값은 다른 프로세스에 `SendMessageTimeout` 으로 보내면 선택과 상관없이 엉뚱하게 와서 쓰지 않음), Scintilla `SCI_GETSELECTIONSTART/END`, UIA 는 선택 범위를 접기 전 `CompareEndpoints`. 크롬 주소창처럼 "문서 처음~커서" 를 주는 컨트롤 때문에 `TextCaret.Pick` 이 커서 사각형을 버린 경우(CaretRejected)는 선택으로 보지 않음 | 배지 테두리(`BadgeMark.Selection`): 흰 펜 위 짙은 점선 펜. 그림 크기·자리는 그대로. 밑줄은 막대를 16×3 에서 16×5 로 키워 짙은 빗금 타일로 채움(배지색이 어두우면 흰 빗금, 고대비는 창 글자색). 막대 위쪽 자리는 그대로이고 아래로만 자람 |
| 비밀번호 칸 경고 | UIA `IsPassword`, Win32 표준 입력칸의 `ES_PASSWORD` 스타일·`EM_GETPASSWORDCHAR`. 위험 = 한글 입력 또는 Caps Lock(표시 설정과 무관) | 주의 말풍선 + 펄스. `PasswordGuard` 가 들어올 때·위험이 바뀔 때만 알림. 다른 창·포커스 창으로 옮기면 바로, caret 을 두 번 잇달아 못 찾으면(입력칸 밖) 내림(`CalloutFocus`) |
| 포커스 뺏김 경고 | 활성 창이 바뀔 때 직전 1초 안에 타이핑했고 1초 안에 마우스·Alt·Win·Ctrl 을 쓰지 않았으면 지켜보기 시작, 0.04~0.7초 사이에 `GetLastInputInfo` 의 마지막 입력 시각이 갱신되고 마우스를 움직이지 않았으면 경고(`FocusStealGuard`). 그때 바뀌기 전 창이 없어졌거나 숨었으면(`IsWindow`·`IsWindowVisible`, 대화상자를 닫은 것) 알리지 않음. 작업 표시줄·시작·검색·Alt+Tab·바탕화면·이모지 패널은 제외 | 바뀌기 전 창의 caret 자리에 주의 말풍선(앞으로 나온 앱의 파일 설명 또는 실행 파일 이름, 두 창의 앱 이름이 같으면 "○○ 의 다른 창"). 말풍선이 앞으로 나온 창(DWM 의 보이는 테두리)과 겹치면 커서 반대쪽, 그래도 겹치면 그 창 바깥 아래·위 가장자리(커서에 가까운 쪽부터)에 두고 꼬리가 그 창을 가리킴(`CalloutLayout`). 활성 창이 다시 바뀌면 바로 내림(끼어든 창의 포커스·caret 과는 무관, `CalloutFocus`), 보이는 동안 마우스 단추를 누르면 내림 |

말풍선은 배지의 반대쪽(배지가 커서 위면 아래, 아래쪽 위치·밑줄 모양이면 위)에 두고 꼬리가 커서 왼쪽 끝을 가리킵니다(`CalloutLayout`).
포커스 뺏김 경고만은 배지가 입력을 따라 새 창으로 갔으므로 커서 아래를 먼저 고르고, 앞으로 나온 창을 가리지 않는 자리를 찾습니다.
클릭은 아래 창으로 통과하고, 마우스를 몸통 위에 올리면 25% 불투명도로 옅어져 아래 글이 비칩니다(뜰 때 이미 그 자리에 있던 포인터는 움직이기 전까지 세지 않음).
설명 글은 띄어쓰기 자리에서만 줄바꿈하고 네 줄까지 보입니다(`CalloutText`. GDI+ 는 한글을 글자 사이 어디서나 끊습니다).
경고에 넣는 앱 이름은 실행 파일 설명이 "이름: 설명" 꼴이면 콜론 앞만, 그래도 길면 40자까지 씁니다(`CalloutText.ShortAppName`).
색은 정보 = 테마의 카드색에 강조색을 조금 섞은 바탕과 강조색 띠, 주의 = Windows 11 InfoBar 의 주의 색, 고대비면 시스템 색입니다(`CalloutStyle`).
테두리는 흰 문서(밝게)·어두운 편집기(어둡게) 바탕과 3:1 이상, 글자는 바탕과 7:1 이상이고 13px 를 정수 px 로 키웁니다. 몸통이 불투명이라
그 안쪽 글자는 ClearType 으로 그립니다(Windows 에서 ClearType 을 껐거나 고대비면 회색 안티앨리어싱).
말풍선 크기는 모니터 배율 × (배지 크기와 Windows 텍스트 크기 중 큰 쪽, 100~225%), 소나는 모니터 배율 × 배지 크기(100~200%)입니다
(`CalloutStyle.Scale`, `Sonar.Scale`). 실험 기능의 "경고 말풍선 크기" 로 비율(설정 파일 `CalloutSizePercent`, 50~200%)을 고르면
말풍선만은 모니터 배율 × 그 비율입니다(0 = 자동).

### UI 언어

문구는 `Core/Strings.cs` 의 두 사전(한국어·영어)에서 키로 찾습니다(`Strings.Get("menu.pause")`). resx 와 위성 어셈블리 대신
코드 사전을 쓰는 이유는 트리밍·단일 파일 exe 에서 리소스 로딩을 신경 쓸 필요가 없고, 두 언어의 키가 같은지·자리표시자 개수가 같은지·
같은 메뉴 안의 니모닉(`&`)이 겹치지 않는지를 단위 테스트(`StringsTests`)가 검사하기 때문입니다. 비유하면 두 권의 사전을 나란히
놓고 표제어가 빠진 쪽을 찾는 것입니다.

언어는 설정 `Language`(Auto/Korean/English) 로 정하고, Auto 는 `CultureInfo.CurrentUICulture` 가 한국어인지로 판단합니다.
설정 창에서 언어를 바꾸면 `SettingsForm` 이 `LanguageChanged` 를 올리고, `BadgeForm` 이 같은 편집 상태(되돌리기 기준값 포함)를
이어받는 새 창(`Reopen`)으로 갈아 끼운 뒤 트레이 메뉴를 다시 만듭니다. 배지 글자(`한`/`A`)와 로그는 언어와 무관합니다.

### 테마(밝게/어둡게)

.NET 8 의 WinForms 는 Windows 다크 모드를 스스로 따르지 않습니다(.NET 9 부터 실험적 지원). 그래서 `App/Theme.cs` 가
레지스트리 `HKCU\...\Themes\Personalize\AppsUseLightTheme` 를 읽어 창·컨트롤 색을 직접 입히고, 제목 표시줄은
`DwmSetWindowAttribute(DWMWA_USE_IMMERSIVE_DARK_MODE)` 로 요청합니다. 설정 창의 카드(`SettingsCard`)는 Windows 11 설정 카드 모양
(아이콘·제목·설명 + 둥근 테두리)으로 직접 그리고, 어두운 테마에서는 페이지 스크롤바도 `SetWindowTheme("DarkMode_Explorer")` 로 어둡게 합니다.
트레이 메뉴와 고르기 상자의 목록은 `FlatMenuRenderer` 가 그라데이션 없는 평면으로 그리고, Windows 11 에서는 `DWMWA_WINDOW_CORNER_PREFERENCE` 로 모서리를 둥글게 합니다.
단축키 등록 실패·업데이트 결과·설정 가져오기 같은 대화상자도 같은 테마를 입힌 `ThemedDialog`(TaskDialog 와 같은 구성: 아이콘·굵은 제목·본문·명령 링크·"자세히" 펼침)로 띄웁니다.
고대비 모드에서는 시스템이 그리는 TaskDialog 를 그대로 쓰고, 프로그램이 끝나는 치명적 오류 안내는 늘 TaskDialog 입니다.
고대비 모드에서는 아무 색도 입히지 않고 시스템 색을 그대로 씁니다.

설정 창의 토글·슬라이더·버튼·타일·색 견본·고르기 상자는 `ThemedControl` 자손이 직접 그리고(`App/Controls.cs`, `App/SettingsControls.cs`),
입력칸은 테두리 없는 TextBox 를 `InputFrame` 이 둥근 틀로 감쌉니다. WinForms 기본 컨트롤은
테마 엔진이 밝은 모양으로만 그리기 때문입니다. 크기는 `GetPreferredSize` 로 레이아웃 엔진에 알리고(AutoSize), 그리기 치수는
`DeviceDpi` 로 물리 픽셀을 계산하므로 폼의 DPI 자동 배율과 이중으로 곱해지지 않습니다. 토글의 손잡이 이동은 Windows
"애니메이션 효과" 설정을 따릅니다.

### 앱 수명 주기

| 단계 | 하는 일 |
|---|---|
| 시작 | `--debug` 확인 → 로그 폴더 준비 → (`--apply-update`·`--render-sheet`·`--render-hero` 면 그 일만 하고 종료) → **뮤텍스**로 중복 실행 확인(두 번째면 기존 인스턴스의 배지 창을 찾아 `AllowSetForegroundWindow` 로 창을 앞으로 가져올 권리를 넘기고 `ImeBadge.ShowSettings` 창 메시지를 보내고 종료. 배지 창은 숨겨진 소유 창이라 broadcast 가 닿지 않는다) → 예외 처리기 설치 → 설정 로드(예전 위치 이관) → 자동 시작 경로 갱신 → 첫 실행이면 설정 창(모양 페이지)을 바로 연다(실행해 준 쪽에게서 받은 권리를 `AllowSetForegroundWindow(자기 PID)` 로 붙잡아 두어 다른 창 뒤에 깔리지 않게) |
| 3초 후 | 첫 실행이면 풍선 알림. 마지막 확인이 24시간 전이면 업데이트 확인(개발 빌드 0.0.0 은 건너뜀) |
| 업그레이드 | 업데이트 창에서 "지금 업그레이드" → 파일 내려받기 → SHA-256 검증 → 적용 → 프로그램 종료(설치 프로그램/새 exe 가 다시 띄움) |
| 예외 | UI 스레드 예외는 `errors.log` 에 남기고 계속. 20회 넘으면 안내 후 종료. Poll 안의 예외는 처음 5회만 자세히 기록 |
| 종료 | 훅 해제, 단축키 해제, 트레이 아이콘 제거 |

### 자동 업그레이드

**한 줄 설명**: 업데이트 창에서 **지금 업그레이드**를 누르면 새 버전을 알아서 받아 설치하고 프로그램을 다시 띄웁니다.
브라우저를 열거나 설치 프로그램을 직접 실행할 일이 없습니다.

비유하면 두 가지 방법이 있습니다. 설치해서 쓰는 경우는 **같은 집에 새 가구를 들이는 것**(설치 프로그램이 조용히 다시 돌아
옛 파일을 새 파일로 바꿉니다)이고, 무설치 exe 는 **교대 근무**입니다. 실행 중인 exe 는 자기 자신을 덮어쓸 수 없으니,
새로 받은 exe 가 문 앞에서 기다렸다가 내가 나간 뒤 들어와 명패를 바꿔 달고 근무를 시작합니다.

어느 단계에서 실패하더라도 **쓰던 버전은 그대로** 남습니다(교체 직전에 옛 exe 를 `.old` 로 밀어 두고, 복사가 실패하면 되돌립니다).

| 단계 | 하는 일 | 코드 |
|---|---|---|
| 1. 형태 판별 | Inno Setup 의 제거 정보 키(`...\Uninstall\{AppId}_is1`)의 `InstallLocation` 이 지금 exe 폴더와 같으면 **설치본**, 아니면 **무설치 exe**. 무설치는 빌드 상수 `SELF_CONTAINED` 로 self-contained / framework-dependent 를 구분 | `App/Updater.cs` |
| 2. 파일 고르기 | 릴리스 첨부 파일에서 형태와 **지금 돌고 있는 프로세스의 아키텍처**(x64 / arm64)에 맞는 이름을 고름 (`ImeBadge-Setup-<버전>-<arch>.exe` / `ImeBadge-win-<arch>-selfcontained.exe` / `ImeBadge-win-<arch>.exe`). 다른 아키텍처의 파일은 절대 고르지 않고, x86 처럼 릴리스가 없는 아키텍처면 다운로드 페이지로 물러남 | `UpdatePackage.Pick` |
| 3. 내려받기 | `%LOCALAPPDATA%\ImeBadge\update` 에 받으면서 SHA-256 을 같이 계산. 받는 중에는 `.part` 이름이라 중간에 끊겨도 반쪽 파일이 남지 않음. 200 MB 상한 | `UpdateChecker.DownloadAsync` |
| 4. 검증 | 릴리스의 `SHA256SUMS.txt` 와 대조. 목록에 없거나 해시가 다르면 적용하지 않고 받은 파일을 지움 | `UpdatePackage.ExpectedHash` |
| 5. 적용(설치본) | `/SILENT /SUPPRESSMSGBOXES /NOCANCEL /NORESTART /RESTARTAPP /CURRENTUSER(또는 /ALLUSERS) /DIR="<기존 위치>" /TASKS="<현재 상태>"` 로 실행. 모든 사용자용 설치면 UAC 로 권한 상승 | `Updater.RunInstaller` |
| 5'. 적용(무설치) | 새 exe 를 `--apply-update --target <옛 exe> --pid <내 PID> --restart` 로 띄우고 종료. 새 exe 가 옛 프로세스를 기다렸다가 제 몸을 그 자리에 복사하고 실행. exe 폴더에 쓸 수 없으면 UAC 로 권한 상승하되, 다시 띄울 때는 explorer 에 부탁해 보통 권한으로 실행 | `Updater.RunApply` |
| 6. 뒤처리 | 다음 정상 실행 때 `update` 폴더를 비움 | `Updater.CleanStaging` |

`/RESTARTAPP` 은 Inno Setup 의 기본 옵션이 아니라 `installer/ImeBadge.iss` 가 알아보는 우리 옵션입니다(조용한 설치가
끝난 뒤 `[Run]` 항목으로 프로그램을 다시 띄웁니다. 권한 상승된 설치에서도 보통 권한으로 돌도록 `explorer.exe` 를 거쳐 실행).
`/TASKS` 를 넘기는 이유는 조용한 설치가 "추가 작업"을 기본값으로 되돌리기 때문입니다 — 꺼 둔 자동 시작이 업그레이드로
되살아나지 않게 지금 상태를 그대로 전달합니다.

주소는 `SafeUrl` 로 한 번 더 걸러 **https + github.com** 인 주소에서만 받습니다. 사전 릴리스(`latest`, `dev-*`)는
GitHub API 의 `releases/latest` 가 돌려주지 않으므로 자동 업그레이드 대상이 아닙니다(개발 빌드 `0.0.0` 은 확인 자체를 건너뜀).

### 트리밍(self-contained 약 19 MB)

self-contained exe 크기를 줄이는 설정은 `src/ImeBadge/ImeBadge.csproj`에 있습니다. 비유하면 이삿짐을 쌀 때
안 쓰는 물건은 버리고(트리밍), 남은 것은 압축팩에 넣는(압축) 것입니다.

| 설정 | 효과 |
|---|---|
| `EnableCompressionInSingleFile` | 번들 안의 어셈블리를 압축. 첫 실행이 수백 ms 느려짐 |
| `PublishTrimmed` + `TrimMode=full` | 트리머(ILLink)가 실제로 쓰이는 코드만 남김 |
| `SatelliteResourceLanguages=en` | 프레임워크의 13개 언어 번역 리소스 DLL 제외 |
| `ILLinkTreatWarningsAsErrors=false` | C# 경고는 오류로 다루되(TreatWarningsAsErrors) WinForms 프레임워크가 내는 트리머 경고는 제외 |

트리밍이 되게 하려고 손본 것들:

- **WPF를 참조하지 않음.** UI Automation을 WPF 래퍼 대신 COM으로 직접 호출합니다(`Native/Uia.cs`).
- **`ILLink.LinkAttributes.xml`.** WinForms가 쓰는 `ICommand` 인터페이스에 `[TypeConverter("...CommandConverter, PresentationFramework")]`
  속성이 붙어 있어, 트리머가 이 문자열을 따라가 WPF 전체(약 45 MB)를 살려 둡니다. 이 속성 인스턴스만 지워 고리를 끊습니다.
- **`ILLink.Descriptors.xml`.** COM 인터페이스는 메서드 선언 순서가 곧 vtable 슬롯이라, 안 쓰는 자리표시자 메서드를
  트리머가 지우면 엉뚱한 함수가 호출됩니다. `Uia`·`Tsf` 형식과 .NET 자체의 COM 인터페이스(`System.Runtime.InteropServices.ComTypes`)를
  통째로 보존합니다. 후자는 WinForms 클립보드(OLE)가 쓰는데, 잘려 있으면 `Clipboard.SetText` 가 프로세스를 즉시 끝냅니다.
- **WinForms 어셈블리 통째로 보존 (`TrimmerRootAssembly`).** WinForms는 실행 중에야 필요해지는 COM 인터페이스가 많아
  멤버 단위로 자르면 창을 만드는 순간 `TypeLoadException`으로 죽습니다(`Control.SetAcceptDrops`의 `IDropTarget`).
  `System.Windows.Forms`와 `System.Windows.Forms.Primitives`는 자르지 않고, 나머지 런타임만 자릅니다. 약 5 MB를 더 쓰는 대신 안전합니다.
- **JSON source generator.** 트리밍하면 리플렉션 기반 `JsonSerializer`가 꺼지므로 설정 저장과 GitHub API 응답 파싱은 컴파일 시점에
  생성된 코드(`SettingsJsonContext`, `GitHubJsonContext`)를 씁니다.
- **`BuiltInComInteropSupport=true`.** 트리밍 기본값은 COM 호출을 끄는 것이라 명시적으로 켭니다.
- **디버깅 전용 파일 제외.** `mscordaccore`, `createdump` 등 디버거·크래시 덤프용 파일은 실행에 필요 없어 뺍니다.

COM 인터페이스가 잘리는 사고는 CI 가 막습니다. CI 는 self-contained 를 단일 파일이 아닌 폴더로 한 번 더 publish 하고(x64),
`tools/ComTrimCheck` 로 `[ComImport]`·`[InterfaceType]` 인터페이스마다 트리밍 전 원본(NuGet 캐시의 런타임 팩, 앱의 빌드 출력)과
메서드 개수를 비교합니다. 하나라도 줄었으면 그 형식 이름(예: `IEnumFORMATETC — 메서드 4 → 2개 (잘림: Skip, Clone)`)을 찍고
실패하니, `ILLink.Descriptors.xml` 에 그 형식을 보존하도록 추가하면 됩니다. 디자인 타임에만 쓰는 `IToolboxService` 는 허용 목록에 있습니다.

WinForms는 .NET 8에서 공식적으로 트리밍 미지원(`NETSDK1175`)이므로 `_SuppressWinFormsTrimError`로 경고를 끄고 씁니다.
트리밍된 빌드에서 특정 기능이 깨지면 `-p:PublishTrimmed=false` 로 트리밍만 끄면 66 MB짜리 안전한 빌드가 됩니다.

### 알려진 한계와 다음 단계

- **Chrome / Edge / Electron 앱**은 UI Automation 경로로 caret을 찾습니다. 접근성 API를 처음
  건드리는 순간 브라우저가 접근성 트리를 켜므로 아주 무거운 페이지에서는 약간 느려질 수 있습니다.
- **UWP 앱**(설정, 일부 스토어 앱)은 껍데기 창(ApplicationFrameHost) 대신 안쪽 CoreWindow 를 조사하고 TSF 경로를 먼저 읽습니다.
  그래도 caret 을 못 찾는 컨트롤이 있을 수 있습니다(`--debug` 로그의 `uia:none` 항목을 이슈에 올려 주세요).
- **터미널**(Windows Terminal)은 IMM32 상태 보고가 부정확해 TSF 전역 compartment 를 먼저 읽습니다. Windows 설정 → 시간 및 언어 →
  입력 → 고급 키보드 설정에서 "앱 창마다 다른 입력 방법 사용" 을 켰다면 전역 값이 활성 창과 다를 수 있습니다.
- **자체 커서를 그리는 터미널** 중에는 Win32 caret 도, 접근성 텍스트 정보도, IMM 조합 창 위치도 노출하지 않아
  API 로는 커서 위치를 알 수 없는 것이 있습니다. 그런 앱에서는 배지가 뜨지 않으니 트레이 아이콘으로 한/영 상태를 확인하세요.
  Xshell 8 은 커서를 작은 자식 창으로 그려 그 창으로 찾습니다. 스크롤백을 올려 커서가 화면 밖에 있을 때만 배지가 숨겨지고,
  다시 입력해 커서가 보이면 돌아옵니다.
  - SecureCRT 처럼 접근성용 "추적 가능한 삽입 캐럿" 옵션이 있는 터미널이라면 그 옵션을 켜 두세요
    (그러면 1순위 Win32 caret 경로가 정확히 커서를 따라갑니다).
- **herdr-app** 은 커서 위치를 알려 주지 않아 창을 캡처해 그려진 블록 커서를 찾습니다. 막대(|)·밑줄 모양 커서는 찾지 못하고,
  화면에 커서와 비슷한 칸이 여럿이면 커서가 한 번 깜빡이거나 첫 글자를 칠 때까지(보통 1초 안) 배지가 창 왼쪽 아래에 있습니다.
  캡처한 화면은 메모리에서만 보고 저장하지 않습니다.
- **코드 서명**은 아직 없습니다. 시크릿을 넣으면 CI 가 자동으로 서명합니다([docs/release.md](docs/release.md)).
- **배지가 안 뜬 앱 찾기**는 폴링하는 순간에 스페이스·백스페이스가 눌려 있어야 셉니다(키보드 훅을 걸지 않으므로). 배지가 숨은 동안은 폴링이
  0.3초로 느려져 놓치는 키가 많지만 몇 단어만 입력해도 3번은 넘습니다. 창 모드 게임에서 스페이스로 점프한 것도 "커서 위치를 알려 주지 않는 앱"
  으로 오를 수 있으니 [무시]하세요. 관리자 권한 여부를 알 수 없는 보호된 프로세스는 "커서 위치를 알려 주지 않는 앱" 으로 보입니다.
- **일본어·중국어 IME** 는 지원하지 않습니다(`?` 표시). 한국 사용자 우선으로 개발 중입니다.

## 라이선스

Apache License 2.0 — [LICENSE](LICENSE) 참고.
