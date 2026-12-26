param([string]$Windhawk = (Join-Path $env:ProgramFiles "Windhawk"))
$out = Join-Path $PSScriptRoot '..\dist'
[IO.Directory]::CreateDirectory($out) | Out-Null
$ErrorActionPreference = 'Stop'
$src = [IO.File]::ReadAllText("$PSScriptRoot\..\windhawk\mac-island-dock.wh.cpp")
function Get-ModSnippet([string]$start, [string]$end) {
  $i = $src.IndexOf($start,[StringComparison]::Ordinal)
  $j = $src.IndexOf($end,$i+1,[StringComparison]::Ordinal)
  if ($i -lt 0 -or $j -lt 0) {throw $start}
  $src.Substring($i,$j-$i)
}
$baseTime=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$data=@{windows=@(
 @{label='5h';used_percentage=27;resets_at=$baseTime+5000},
 @{label='7d';used_percentage=61;resets_at=$baseTime+90000}
)}
$s17 = $(Get-ModSnippet 'struct AiLimit {' '// An agent''s limits as last read')
$s18 = $(Get-ModSnippet 'constexpr double kAiUsageWarn' 'constexpr double kAiUsageHigh')
$s19 = $([regex]::Match($src,'constexpr double kAiUsageHigh = \d+;').Value)
$s20 = $(Get-ModSnippet 'double AiUsedNow(' '// The limit that stops the agent first')
$s21 = $(Get-ModSnippet 'int AiUsageRgb(double used)' '// The limit the pill shows' | ForEach-Object { $_.Substring(0,$_.IndexOf('// How long until a time')) })
$s24 = $(Get-ModSnippet 'std::wstring AiTimeLeft(' '// The limit the pill shows')
$s30 = $(Get-ModSnippet 'win.limit.used = std::clamp(used' 'win.limit.resetsAt = AiCustomSeconds')
$s32 = $(Get-ModSnippet 'const double shown = AiDisplayPercent(limit, used);' 'text(percent, m_valueFormat.get(), labelRow,')
$s34 = $(Get-ModSnippet 'const float fill =' 'if (fill > 0.5f)' | ForEach-Object { $_.Substring($_.LastIndexOf('const float fill =')) })
$keys=Get-ModSnippet 'constexpr WCHAR kChatGptButtonKey' '// What tells a slot from the others of its kind'
$tip=Get-ModSnippet 'static std::wstring CodexResetText(' 'std::wstring Island::ItemTip('
$mediaTip=Get-ModSnippet "    // What's playing: its whole title and its artist" '    if (item == IslandItem::Desktops) {'
$visualizerTip=Get-ModSnippet '    if (item == IslandItem::Visualizer) {' '    if (item == IslandItem::Lyrics) {'
$updateMedia=Get-ModSnippet 'void Island::UpdateMediaShown() {' '// Whether a visible window of another app'
$now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$test=@"
#include <algorithm>
#include <string>
#include <cassert>
#include <cmath>
#include <cstdio>
#include <vector>
#include <windows.h>
std::wstring ExpandedPath(const std::wstring& path){return path;}
$s17
$s18
$s19
$s20
$s21
$keys
struct Win {std::wstring label; AiLimit limit;};
struct Provider {std::vector<Win> windows;};
std::vector<Provider> g_aiCustom(1);
$tip
// Exercise the actual tooltip branches and media transitions with a fake clock.
enum class IslandItem { Media, Visualizer, Other };
struct Island {
 struct State {bool present=false, playing=false; std::wstring title,artist,appId;} m_mediaShown,m_mediaState;
 struct {void Close(){}} m_mediaPanel,m_lyricsPanel;
 struct {bool islandMediaAlways=false;} g_settings;
 bool m_mediaWanted=false;
 double now=10, m_mediaGoneAt=0, m_mediaSince=0, m_mediaMarqueeStart=0, m_musicStoppedAt=0;
 double m_playSwap=0, m_playSwapVelocity=0, m_tipHideAt=0, kMediaLinger=1, kMediaMinShown=2;
 HWND m_hwnd=nullptr;
 int kMediaTimerId=0, updates=0;
 IslandItem m_hover=IslandItem::Visualizer;
 std::wstring m_hoverApp,m_mediaAppName,m_tooltipKey=L"viz",m_tipDrawnKey=L"viz",shown;
 std::wstring ItemTipKey(IslandItem, const std::wstring&) const {return L"viz";}
 void ShowTrayTip(const std::wstring& key){
   assert(m_tooltipKey.empty() && m_tipDrawnKey.empty());
   m_tipDrawnKey=m_tooltipKey=key; shown=ItemTip(m_hover); ++updates;
 }
 double NowSeconds(){return now;}
 void KillTimer(HWND,int){}
 void SetTimer(HWND,int,UINT,void*){}
 void UpdateLyrics(){} void StartAnimating(){} void StopSongNotice(){}
 std::wstring AppDisplayName(const std::wstring& id){return id;}
 std::wstring MediaTitleText() const {return m_mediaShown.title.empty()?m_mediaAppName:m_mediaShown.title;}
 std::wstring Tr(const wchar_t* en,const wchar_t*) const {return en;}
 std::wstring ItemTip(IslandItem item) const {
$mediaTip
$visualizerTip
   return {};
 }
 void UpdateMediaShown();
};
$updateMedia
int main(){
 Island p;
 assert(p.ItemTip(p.m_hover)==L"Audio visualizer");
 p.m_mediaState={true,true,L"Лето",L"Кино",L"player"};
 p.UpdateMediaShown(); assert(p.shown==L"Лето\nКино");
 p.UpdateMediaShown(); assert(p.updates==1);
 p.m_mediaState.title=L"Зима"; p.UpdateMediaShown(); assert(p.shown==L"Зима\nКино");
 p.m_mediaState.artist.clear(); p.UpdateMediaShown(); assert(p.shown==L"Зима");
 p.m_mediaState.playing=false; p.UpdateMediaShown(); assert(p.shown==L"Audio visualizer");
 p.m_mediaState.playing=true; p.UpdateMediaShown(); assert(p.shown==L"Зима");
 p.m_mediaState.title.clear(); p.UpdateMediaShown(); assert(p.shown==L"Audio visualizer");
 assert(p.ItemTip(IslandItem::Media)==L"player");
 p.m_mediaState.title=L"Track"; p.UpdateMediaShown();
 p.m_mediaState={}; p.UpdateMediaShown(); p.now+=3; p.UpdateMediaShown();
 assert(p.shown==L"Audio visualizer");
 p.m_hover=IslandItem::Other; p.m_mediaState={true,true,L"Next"}; p.UpdateMediaShown();
 assert(p.shown==L"Audio visualizer");
 puts("PASS visualizer title, artist, song change, pause, resume, fallback and stop");
 long long now=$now;
 assert(CodexResetText(0,now)==L"время сброса неизвестно");
 assert(CodexResetText(now,now)==L"ожидание обновления");
 assert(CodexResetText(now+30,now).starts_with(L"меньше минуты"));
 assert(CodexResetText(now+5040,now).starts_with(L"1 ч 24 мин"));
 assert(CodexResetText(now+86400,now).starts_with(L"1 д  ·"));
 auto& list=g_aiCustom[0].windows;
 list.push_back({L"7d",{10,now+99999,0,false}});
"@
foreach ($window in $data.windows){
 $label=$window.label
 $unix=[long]$window.resets_at
 $left=100-[int]$window.used_percentage
 $when=[DateTimeOffset]::FromUnixTimeSeconds($unix).ToLocalTime().ToString("dd.MM 'в' HH:mm")
 $k=if($label -eq '5h'){'kLocalFiveTip'}else{'kLocalWeekTip'}
 $test+=@"
 list.push_back({L"$label",{$($window.used_percentage),$unix,0,true}});
 assert(CodexTip($k,3,false,now).find(L"$when")!=std::wstring::npos);
 assert(CodexTip($k,3,false,now).find(L"$left%")!=std::wstring::npos);
"@
}
$test+=@"
 for(int state=0;state<=4;++state) for(bool manual: {false,true}) {
   const auto logo = CodexTip(kChatGptButtonKey,state,manual,now);
   assert(logo.starts_with(L"Открыть ChatGPT\n"));
   assert(std::count(logo.begin(),logo.end(),L'\n')==1);
   assert(logo.find(L"5ч")==std::wstring::npos && logo.find(L"Нед.")==std::wstring::npos);
   assert(logo.find(L"сброс")==std::wstring::npos && logo.find(L":")==std::wstring::npos);
   assert(logo==CodexTip(kChatGptButtonKey,state,manual,now+98000));
   for(auto k: {kLocalFiveTip,kLocalWeekTip}){
     const auto value = CodexTip(k,state,manual,now);
     assert(value.find(L"До сброса")!=std::wstring::npos);
     assert(std::count(value.begin(),value.end(),L':')==1);
     assert(value.find(L"Happ")==std::wstring::npos);
   }
 }
 assert(CodexTip(kChatGptButtonKey,3,false,now)==L"Открыть ChatGPT\nHapp подключён");
 puts("PASS logo has no resets in all 10 VPN cases; one local time per limit");
 for (auto k : {kChatGptButtonKey,kLocalFiveTip,kLocalWeekTip}) {
    auto text=CodexTip(k,3,false,now);
    char utf8[2048]{};
    WideCharToMultiByte(CP_UTF8,0,text.c_str(),-1,utf8,sizeof utf8,nullptr,nullptr);
    puts(utf8);
 }
 assert(CodexTip(kLocalFiveTip,3,false,now).find(L"Нед.")==std::wstring::npos);
 assert(CodexTip(kLocalWeekTip,3,false,now).find(L"5ч")==std::wstring::npos);
 puts("PASS fixture local date/time, percentages, minute, day, expired, missing");
}
"@
[IO.File]::WriteAllText("$out\tips.cpp",$test)
& "$Windhawk\Compiler\bin\clang++.exe" -std=c++23 -static -D__USE_MINGW_ANSI_STDIO=0 -target x86_64-w64-mingw32 "$out\tips.cpp" -o "$out\tips.exe"
if ($LASTEXITCODE) {throw 'Compile error'}
& "$out\tips.exe"
if ($LASTEXITCODE) {throw 'Tooltip tests failed'}
