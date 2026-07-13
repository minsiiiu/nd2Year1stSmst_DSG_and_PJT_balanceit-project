# BALANCIT (FoodIT Project)

## 개요
2학년 1학기 프로젝트. Firebase Realtime Database 기반 식단/칼로리 관리 C# WPF 데스크톱 애플리케이션.

## 사용 기술
- C# / WPF (.NET Framework 4.7.2)
- Firebase Realtime Database (FireSharp)
- LiveCharts (칼로리 데이터 시각화)
- Newtonsoft.Json

## 주요 화면
- Login / Register : Firebase 인증 기반 로그인·회원가입
- MainWindow : 일일 칼로리 및 섭취 음식 대시보드
- Result / SeeMore : 결과 조회 및 상세 내역 화면

## 실행 방법
1. `App.config.example`을 복사해 `App.config`로 이름 변경
2. 본인 Firebase 프로젝트의 DB URL / Auth Secret 값을 채워넣기
3. Visual Studio에서 `FoodIT_Project.sln` 열기
4. NuGet 패키지 복원 (자동 또는 우클릭 → Restore NuGet Packages)
5. 빌드 및 실행 (F5)

## 문서
- `docs/기말발표_v1.0.0.pptx` : 발표 자료
- `docs/BALANCIT_산출물_통합본.pdf` : 최종 산출물 문서

## 참고
- Firebase 인증 정보는 `App.config`의 `appSettings`로 분리 관리됩니다 (저장소에는 포함되지 않음).
