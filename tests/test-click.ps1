param([string]$Windhawk = (Join-Path $env:ProgramFiles "Windhawk"))
$out = Join-Path $PSScriptRoot '..\dist'
[IO.Directory]::CreateDirectory($out) | Out-Null
$ErrorActionPreference='Stop'
$s=[IO.File]::ReadAllText("$PSScriptRoot\..\windhawk\mac-island-dock.wh.cpp")
function Get-ButtonCode([string]$a,[string]$b) {
 $i=$s.IndexOf($a,[StringComparison]::Ordinal)
 $j=$s.IndexOf($b,$i+1,[StringComparison]::Ordinal)
 if ($i -lt 0 -or $j -lt 0) {throw $a}
 $s.Substring($i,$j-$i)
}
$slot=Get-ButtonCode 'struct IslandSlot {' 'constexpr int kTrayListFont'
$click=Get-ButtonCode '        if (item == IslandItem::AiUsage && key == kChatGptButtonKey) {' '        // The panel the mouse opened'
$hover=Get-ButtonCode 'bool Island::HoverPanel(IslandItem item, const std::wstring& key) {' '    switch (item) {'
$hover=$hover.Replace('Island::','')
$hit=Get-ButtonCode '        if (pt.x >= slot.rect.left && pt.x < slot.rect.right &&' '            // What''s playing: its note'
if($hit.Length -gt 1500){$hit=($hit.Substring($hit.LastIndexOf('        if (pt.x >= slot.rect.left && pt.x < slot.rect.right &&')))}
$body=Get-ButtonCode 'void Island::OnMouseButton(UINT msg, LPARAM lParam) {' 'IslandItem Island::HitTest('
$items=Get-ButtonCode 'enum class IslandItem {' 'struct IslandSlot {'
$pressFilter=Get-ButtonCode 'static bool DismissesHoverTip(UINT msg)' 'LRESULT Panel::HandleMessage('
$dismiss=Get-ButtonCode '    if (DismissesHoverTip(msg)) {' '    // The minimize shortcut (Win+J'
$panelDismiss=Get-ButtonCode '    if (m_buttonTipArmed && DismissesHoverTip(msg)) {' '    switch (msg) {'
$move=Get-ButtonCode '            if (hover != m_hover || hoverApp != m_hoverApp) {' '                // The folded apps out'
$arm=Get-ButtonCode '                std::wstring tipKey =' '                Render();'
$timer=Get-ButtonCode '            if (wParam == kTipTimerId) {' '            if (wParam == kAppsFoldTimerId) {'
$dispatch=Get-ButtonCode 'LRESULT Island::HandleMessage(HWND hWnd' '        case WM_APP_TRAY:'
if (!$dispatch.Contains($dismiss) -or $dispatch.IndexOf($dismiss) -gt $dispatch.IndexOf('case WM_LBUTTONDOWN:')){throw 'Dismiss before tray and panel dispatch'}
if($body.IndexOf($click) -lt $body.IndexOf('if (msg == WM_LBUTTONUP)') -or $body.IndexOf($click) -gt $body.IndexOf('OnClick(item, key);')){throw 'Unexpected release handler'}
$app='OpenAI.Codex_2p2nqsd0c76g0!App'
$cpp=@"
#include <string>
#include <cassert>
#include <cstdio>
#include <windows.h>
struct D2D1_RECT_F {float left,top,right,bottom;};
struct {bool islandWorldClocks=true, islandWorldClocksInClock=true;} g_settings;
$items
$pressFilter
$slot

IslandItem Hit(const IslandSlot& slot, POINT pt, std::wstring* appId) {
$hit
            return slot.item;
        }
        return IslandItem::None;
}
$hover
    return true;
}
int launches=0, panels=0;
struct Tip {
 HWND m_hwnd=nullptr;
 int kTipTimerId=1;
 bool pending=false, hidden=true;
 IslandItem m_hover=IslandItem::None;
 std::wstring m_tooltipKey, m_pendingTipKey, m_hoverApp;
 const std::wstring kAppTipPrefix=L"app:";
 double m_tipShownAt=0, m_tipHideAt=0;
 std::wstring ItemTipKey(IslandItem i,const std::wstring& k){return std::to_wstring((int)i)+L":"+k;}
 enum class ActivityCard {None};
 ActivityCard CardWanted(IslandItem,const std::wstring&){return ActivityCard::None;}
 bool TextBubbleShown(){return false;}
 void KillTimer(HWND,int id){assert(id==kTipTimerId); pending=false;}
 void SetTimer(HWND,int id,UINT,void*){assert(id==kTipTimerId); pending=true;}
 void ShowTrayTip(const std::wstring& key){m_tooltipKey=key; hidden=key.empty(); m_tipShownAt=hidden?0:1;}
 void RenderTrayTip(){assert(!m_tipShownAt && !m_tipHideAt); hidden=true;}
 void Move(IslandItem hover, const std::wstring& hoverApp){
$move
$arm
   }
 }
 int FireTimer(int wParam=1){
$timer
   return -1;
 }
 void Press(UINT msg){
$dismiss
 }
 bool m_buttonTipArmed=true, m_moved=false;
 int m_owner=0, redraws=0;
 void StartPanelAnimation(int){++redraws;}
 void PanelPress(UINT msg){
$panelDismiss
 }
};
struct Panel {bool open=true; bool IsOpen(){return open;} void Close(){open=false;}} m_aiUsagePanel;
void StartAnimating(){}
void EndHoverPanel(bool){}
void ShowTrayTip(std::wstring){}
void OpenApp(std::wstring id){assert(id==L"$app");++launches;}
void RequestSmartChat(){OpenApp(kChatGptStartId);} void Dispatch(IslandItem item,const std::wstring& key) {
$click
 if(item==IslandItem::AiUsage) ++panels;
}
int main(){
 int count=0;
 for(int n=0;n<=(int)IslandItem::Pet;++n){
   auto item=(IslandItem)n;
   if(!HasItemTip(item) && item!=IslandItem::TrayIcon && item!=IslandItem::App) continue;
   ++count;
   for(auto msg : {WM_LBUTTONDOWN,WM_RBUTTONDOWN,WM_MBUTTONDOWN,WM_XBUTTONDOWN,
                   WM_LBUTTONDBLCLK,WM_RBUTTONDBLCLK,WM_MBUTTONDBLCLK,WM_XBUTTONDBLCLK}){
     for(bool early : {false,true}) {
       Tip tip;
       const std::wstring key=item==IslandItem::AiUsage?kLocalFiveTip:L"id";
       tip.Move(item,key);
       assert(tip.pending);
       if(!early) {tip.FireTimer();assert(!tip.hidden);}
       tip.Press(msg);
       assert(tip.hidden && !tip.pending && tip.m_tooltipKey.empty() && tip.m_pendingTipKey.empty());
       tip.FireTimer(); // A timer message already queued cannot reopen the tip.
       tip.Move(item,key);
       assert(tip.hidden && !tip.pending);
       tip.Move(IslandItem::None,L"");
       tip.Move(item,key); tip.FireTimer();
       assert(!tip.hidden);
       tip.PanelPress(msg);
       assert(!tip.m_buttonTipArmed && tip.m_moved && tip.redraws==1);
     }
   }
 }
 assert(count>=40);
 Tip other;
 other.Move(IslandItem::AiUsage,kLocalFiveTip); other.FireTimer();
 for(auto msg : {WM_MOUSEMOVE,WM_MOUSEWHEEL,WM_MOUSEHWHEEL,WM_TIMER,WM_PAINT}){
   other.Press(msg); other.PanelPress(msg);
   assert(!other.hidden && other.m_buttonTipArmed);
 }
 other.Press(WM_LBUTTONDOWN);
 other.Move(IslandItem::AiUsage,kLocalWeekTip); other.FireTimer();
 assert(!other.hidden);
 printf("PASS %d tooltip targets, visible/pending, double clicks, queued timer, re-entry and panels\n",count);
 IslandSlot logo{IslandItem::AiUsage,{0,0,26,30},L"chatgpt-icon.png",27};
 logo.codexIcon=true;
 for(bool bar : {false,true}) {
   logo.codexBar=bar;
   for (POINT pt : {POINT{0,0},POINT{13,15},POINT{25,29}}) {
     std::wstring key;
     auto item=Hit(logo,pt,&key);
     assert(item==IslandItem::AiUsage && key==kChatGptButtonKey && !HoverPanel(item,key));
     Dispatch(item,key);
   }
 }
 assert(launches==6 && panels==0 && !m_aiUsagePanel.IsOpen());
 std::wstring miss;
 assert(Hit(logo,{26,15},&miss)==IslandItem::None && miss.empty());
 auto regular=logo; regular.codexIcon=false;
 for(auto name : {L"5ч",L"Нед.",L"chatgpt-icon.png",L"Claude",L"Codex",L"$app"}){
  regular.text=name;
  const auto key=SlotKey(regular);
  assert(key==name && HoverPanel(regular.item,key));
  Dispatch(regular.item,key);
 }
 assert(launches==6 && panels==6);
 puts("PASS icon hit area, app ID, hover, panel close, 5h/week, other sources and shared PNG");
}
"@
[IO.File]::WriteAllText("$out\click.cpp",$cpp)
& "$Windhawk\Compiler\bin\clang++.exe" -std=c++23 -static -target x86_64-w64-mingw32 "$out\click.cpp" -o "$out\click.exe"
if ($LASTEXITCODE) {throw 'compile'}
& "$out\click.exe"
if ($LASTEXITCODE) {throw 'tests'}
