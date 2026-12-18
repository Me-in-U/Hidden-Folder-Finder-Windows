[English](../../README.md) | [한국어](README.ko.md)

<div align="center">
  <img src="../../HiddenFinder/Assets/app-icon.png" width="88" alt="Hidden Finder" />
  <h1>Hidden Finder</h1>
  <p>숨김 파일과 시스템 폴더, 대체 데이터 스트림을 한눈에 확인하세요.</p>
  <p>지원 환경 | Windows x64 | C# / WPF | .NET 8</p>
  <p><a href="https://github.com/Me-in-U/HiddenFinder/releases/latest/download/HiddenFinder.exe"><strong>Windows용 다운로드</strong></a> | <a href="https://github.com/Me-in-U/HiddenFinder/releases">릴리스 기록</a></p>
</div>

Windows의 **숨김 속성과 시스템 속성**이 설정된 항목뿐 아니라, 일반 파일 목록에 따로 나오지 않는 **대체 데이터 스트림(ADS)**까지 검색하는 프로그램입니다. Windows 11 파일 탐색기를 참고한 화면에서 결과를 확인하고, 필터링하고, 저장할 수 있습니다.

![기본 파일과 폴더 검색 화면](../search-results.jpg)

> 위 이미지는 기본 검색 화면입니다. 현재 버전에는 시스템 속성 포함, ADS 정밀 검색 옵션과 확인 필요 필터가 추가되어 있습니다.

## 주요 기능

| 기능 | 설명 |
| --- | --- |
| 하위 폴더 검색 | 선택한 디렉토리 아래의 숨김 또는 시스템 속성 파일과 폴더를 재귀적으로 탐색 |
| ADS 정밀 검색 | 일반 파일, 하위 폴더와 선택한 폴더 자체에 연결된 별도 데이터 스트림 탐지 |
| 누락 범위 확인 | 접근 거부 또는 ADS 조회 실패 경로와 사유를 확인 필요 항목으로 표시 |
| 실시간 결과 | 검색 중에도 발견한 항목과 진행 상태 확인, 필요할 때 중지 |
| 결과 필터 | 이름 또는 전체 경로 검색, 폴더 / 파일 / ADS / 확인 필요 항목별 표시 |
| 정렬 | 열 제목을 클릭해 이름, 종류, 크기, 수정 날짜 등으로 정렬 |
| 탐색기 연동 | 항목을 두 번 클릭해 해당 위치 열기, 우클릭으로 경로 복사 |
| CSV 저장 | 현재 필터와 정렬을 반영해 Excel에서 열 수 있는 UTF-8 CSV 저장 |

## 시작하기

Windows x64 환경에서 사용할 수 있습니다. 소스 저장소에는 실행 파일이 포함되지 않습니다. 위의 Windows용 다운로드 링크에서 실행 파일을 바로 받을 수 있습니다. 아래 명령으로 독립 실행 배포본을 만들면 **대상 PC에 .NET을 별도로 설치할 필요가 없습니다.**

```powershell
dotnet publish HiddenFinder/HiddenFinder.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
.\dist\HiddenFinder.exe
```

빌드에는 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)가 필요합니다.

1. **폴더 선택**을 누르거나 상단 주소창에 검색할 경로를 입력합니다.
2. **시스템 속성 포함**과 **ADS 정밀 검색** 옵션을 확인합니다. 두 옵션은 기본으로 켜져 있습니다.
3. **검색 시작**을 누릅니다. 검색 중 **중지**하면 그때까지의 결과가 남습니다.
4. 결과 검색창과 항목 종류 필터로 원하는 항목을 찾습니다. **확인 필요**에서는 검색하지 못한 경로와 사유를 확인할 수 있습니다.
5. 항목을 두 번 클릭해 위치를 열거나 **CSV 저장**으로 현재 표시된 결과를 내보냅니다.

명령줄에서 시작 위치를 지정할 수도 있습니다.

```powershell
.\dist\HiddenFinder.exe "C:\Users"
```

## 정밀 검색 안내

**시스템 속성 포함**과 **ADS 정밀 검색**은 기본으로 켜져 있습니다. ADS 결과에는 스트림 이름과 크기가 표시되며, 두 번 클릭하면 원본 파일 또는 폴더의 위치를 엽니다. 파일 개수에는 ADS를 합산하지 않고 별도로 표시합니다. 발견한 항목 합계에는 ADS가 포함되며 확인 필요 항목은 제외됩니다.

ADS는 파일 내용 자체를 읽거나 실행하지 않고 Windows의 스트림 열거 API로 이름과 크기를 조회합니다. 빈 스트림도 포함하며 링크의 대상은 조회하지 않습니다. ADS가 있다는 사실만으로 악성 파일이라는 뜻은 아닙니다. 다운로드 출처 정보처럼 정상적인 용도로도 사용됩니다.

ADS 미지원 파일 시스템 또는 조회 실패는 확인 필요 항목으로 알립니다. 미지원 안내는 검색당 한 번 표시됩니다. 전체 경로 목록에서 사라진 삭제 파일, 손상된 파일 시스템, 운영체제 수준에서 은폐된 항목을 복구하거나 탐지하는 디스크 포렌식 도구는 아닙니다. 접근 권한을 우회하거나 변경하지 않습니다.

구현 참고: [Microsoft FindFirstStreamW 문서](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-findfirststreamw).

## 검색 기준과 제한

- 파일 이름이 아니라 Windows `Hidden` 또는 `System` 속성으로 판단합니다. 시스템 속성 포함 옵션을 끄면 `Hidden`만 검사합니다. 이름이 점으로 시작한다는 이유만으로 결과에 포함하지 않습니다.
- 선택한 폴더 자체는 일반 항목 결과에서 제외하지만 해당 폴더의 ADS는 검사합니다. 숨겨진 폴더 안에서도 각 항목 자체의 속성을 확인합니다. 부모가 숨겨져 있다는 이유만으로 일반 파일을 결과에 포함하지 않습니다.
- 시스템 속성만 있는 파일과 폴더도 기본적으로 표시합니다. 원본 파일의 내용이나 속성은 변경하지 않습니다.
- 접근할 수 없는 경로는 건너뛰고 상태 표시줄에 확인 필요 횟수를 표시합니다. 종류 필터에서 **확인 필요**를 선택하면 경로와 실패 사유를 확인하고 CSV로 저장할 수 있습니다. 관리자 권한은 자동 요청하지 않습니다.
- 순환과 중복 탐색을 방지하기 위해 폴더 링크와 정션은 따라가지 않습니다. 검색 옵션에 맞는 숨김 또는 시스템 속성의 링크 자체는 결과에 표시합니다.
- 크기는 파일의 논리적 크기입니다. 폴더와 링크의 크기는 계산하지 않습니다.
- 검색을 중지했거나 접근 실패가 있으면 부분 결과입니다. 느린 네트워크나 장치의 파일 시스템 호출 중에는 중지가 늦게 반영될 수 있습니다.
- 발견한 결과를 메모리에 보관하므로 항목 수가 매우 많으면 메모리 사용량이 증가합니다.

## 개발 및 검증

Windows와 .NET 8 SDK에서 실행합니다. 별도의 테스트 패키지 없이 실제 임시 파일과 WPF 화면을 검증합니다. ADS 검증에는 NTFS 임시 폴더가 필요합니다. 접근 거부 검증은 테스트 전용 임시 폴더의 권한을 변경한 뒤 복원합니다.

```powershell
# Release 빌드
dotnet build HiddenFinder/HiddenFinder.csproj -c Release

# 숨김/시스템 속성, ADS, 접근 거부, 재귀 탐색, 취소, CSV 검증
dotnet run --project tests/ScannerChecks.csproj -c Release

# 실제 WPF 검색 결과, 필터, 요약, 최소 창 크기 검증
dotnet run --project tests-ui/UiChecks.csproj -c Release
```

| 경로 | 내용 |
| --- | --- |
| `HiddenFinder/` | WPF 화면과 검색 엔진 |
| `HiddenFinder/Assets/` | 앱 아이콘 PNG와 다중 해상도 ICO |
| `tests/` | 검색 엔진 검증 |
| `tests-ui/` | WPF 화면 검증 |
| `scripts/generate_icon.py` | 아이콘 생성 스크립트, Pillow 필요 |
| `docs/` | 실제 실행 화면 스크린샷 |

아이콘은 폴더와 돋보기를 조합한 자체 도형 디자인입니다. 16px부터 256px까지의 ICO 이미지를 실행 파일과 창 아이콘에 포함합니다. README 스크린샷은 문서용 샘플 파일을 실제로 검색한 화면입니다.
