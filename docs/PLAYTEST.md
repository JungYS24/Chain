# CHAIN M4.4 진행자 안내

## 준비

Windows x64와 키보드, 소리를 들을 수 있는 환경을 마련한다. 한 명마다 새 폴더에 배포 ZIP을 풀고 START-HERE.txt를 먼저 읽게 한다. 테스트 참여와 CSV 제공은 자율이다. 모니터링 화면이나 음성을 별도로 녹화하지 않는다. 연락처와 로그를 분리하고 합의한 보관 기간 뒤 삭제한다. 외부 전달물에는 진행자 문서, 원본 로그, 저장 파일을 넣지 않는다.

## 20~30분 진행안

1. 시작 전에 로그 기록 항목과 중단 방법을 설명하고 동의를 확인한다. 시연하지 않는다.
2. 처음 5분은 “원하는 대로 움직여 보세요”라고만 안내한다. 스스로 움직인 시간, 멈춘 구간과 벽에서 놓치는 동작을 적는다.
3. 이후 “밖에서 물자를 모아 지부에서 동면해 보세요”라고 안내한다. 귀환 시점, 징후 종류, 시간 제한은 알려 주지 않는다. 위험 앞에서 되돌아가거나 더 모으러 간 상황을 기록한다.
4. 종료 후 무엇을 보고 돌아갔는지, 첫 사망 전후 행동이 어떻게 달라졌는지, 계속하고 싶은지 물어본다. 자발적인 재출발을 자동 부활과 구분한다.
5. Esc로 종료하고 제공에 동의한 사람의 CSV만 받는다. 시각과 위치가 포함되므로 공개 저장소에 올리지 않는다.

## 기록 해석

PlaytestLogs 폴더에 실행마다 한 파일이 생긴다. 에디터에서는 프로젝트 루트, Windows 빌드에서는 실행 파일 옆이다. 세션 ID는 매 실행 무작위로 생성한다. Windows 빌드의 chain-cycle.json도 실행 파일 옆에 있어 새 폴더에서 시작하면 이전 테스트와 섞이지 않는다.

- utc는 UTC 시각, session_s는 시작 이후 실제 초, cycle_s는 게임 내 해당 시도의 경과 초다. 실제 시간은 비활성 구간도 포함할 수 있다. attempt는 세션 내 시도 번호이며 cycle은 동면할 때만 증가한다.
- room 이벤트는 진입한 방과 진행 방향(up, down, left, right)을 나타낸다. 방 번호는 위층부터 각 층 왼쪽에서 오른쪽 순으로 0~17, x와 y는 발 중심 월드 좌표다. shelter는 첫 방 0, 9번째 방 1, 18번째 방 2, 외부 -1이다. depart는 나간 지부 번호를 기록한다.
- spawn은 시작 또는 부활이다. depart와 return은 경계 통과마다 기록한다. 지부에 머무는 동안 중복 기록하지 않는다. phase는 환경 단계 변화다.
- gather는 획득 직후, deposit과 hibernate 및 death는 자원 변경 직전 값이다. food와 chemical은 소지량, stored_food와 stored_chemical은 해당 지부의 보관량이며 외부에서는 0이다.
- Pit은 구덩이, FallImpact는 낙하 충격, Hunter는 위협 생물, Debris는 낙하물, Disaster는 재앙 마감 후 외부 노출이다. Unknown은 원인이 지정되지 않은 호출이다.
- end는 정상 종료 또는 씬 해제다. 비정상 종료 시 마지막 이벤트까지만 남을 수 있다. debug가 한 번이라도 1인 실행은 정식 집계에서 제외한다.

## 분석

프로젝트 루트의 PowerShell에서 아래처럼 실행한다. CSV는 별도 폴더에 모은다.

~~~powershell
$rows = @(./tools/Measure-Chain.ps1 -Folder ./PlaytestLogs)
$rows | Export-Csv ./PlaytestLogs/attempts.csv -NoTypeInformation -Encoding UTF8
$rows | Where-Object Result -eq death | Group-Object Cause,Room
$rows | Where-Object { $_.Departures -gt 0 -and $_.Result -ne 'unfinished' } |
    Group-Object { if ($_.PreviousDeaths -lt 3) { 'early' } else { 'later' } } |
    ForEach-Object {
        $n = $_.Count
        $ok = @($_.Group | Where-Object BeforeDisaster).Count
        [pscustomobject]@{ Group=$_.Name; Attempts=$n; EarlyReturns=$ok; Rate=$ok/$n }
    }
~~~

H1은 자유 탐색 중 자발적으로 5분 이상 움직이는지 관찰한다. H2는 외출한 완료 시도 중 재앙 이전에 한 번 이상 돌아온 비율이다. 같은 실행에서 사망 3회 전후를 비교하고 분모를 함께 보고한다. 첫 방에서 일찍 동면한 경우 징후를 학습한 증거로 해석하지 않는다. 20~30분으로 반복 관측이 부족할 수 있어 별도 장시간 세션을 잡는다. H3은 귀환 후 재외출과 사망 시 소지량을 관찰 메모와 대조한다. H4는 재시도 의향과 실제 재출발로 본다. 동면 전후 1·5·8·12·15번째 방에서 경로가 바뀌었는지 물어본다. M4.1 및 M4.2 결과와 구분해 집계한다.

## 재빌드

Unity 6000.3.11f1의 CHAIN > Build M4 Windows를 사용한다. Builds/CHAIN-M4에서 CHAIN.exe, CHAIN_Data, D3D12, MonoBleedingEdge, UnityPlayer.dll, UnityCrashHandler64.exe 및 START-HERE.txt만 새 ZIP에 담는다. 이전 저장과 로그, 디버그 심볼 폴더는 제외한다. 배치 모드 실행은 로깅 확인 후 자동 종료하므로 일반 테스트에서는 실행 파일을 더블클릭한다.
