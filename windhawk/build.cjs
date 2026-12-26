const fs = require('node:fs'), path = require('node:path'), cp = require('node:child_process');
const source = fs.readFileSync(path.join(__dirname,'mac-island-dock.wh.cpp'),'utf8');
const extra = source.match(/^\/\/ @compilerOptions (.+)$/m)[1].trim().split(/\s+/);
const home = process.argv[2] || path.join(process.env.ProgramFiles, 'Windhawk');
const engine = process.argv[3] || '1.7.3';
for(const [arch,platform] of [['32','i686'],['64','x86_64']]){
  const folder=path.join(__dirname,'..','dist',arch);
  fs.mkdirSync(folder,{recursive:true});
  const dest=path.join(folder,'mac-island-dock-helper.dll');
  const args=['-std=c++23','-O2','-shared','-DUNICODE','-D_UNICODE','-DWINVER=0x0A00','-D_WIN32_WINNT=0x0A00','-D_WIN32_IE=0x0A00','-DNTDDI_VERSION=0x0A000008','-D__USE_MINGW_ANSI_STDIO=0','-DWH_MOD','-DWH_MOD_ID=L"mac-island-dock-helper"','-DWH_MOD_VERSION=L"3.5.0"',path.join(home,'Engine',engine,arch,'windhawk.lib'),'-x','c++','-','-include','windhawk_api.h','-target',platform+'-w64-mingw32','-Wl,--export-all-symbols','-o',dest,...extra];
  const p=cp.spawn(path.join(home,'Compiler','bin','clang++.exe'),args,{cwd:path.join(home,'Compiler'),windowsHide:true,stdio:['pipe','inherit','inherit']});
  p.on('error',err=>{ console.error(err.message); process.exitCode=1; });
  p.stdin.on('error',err=>{ console.error(err.message); process.exitCode=1; });
  p.stdin.end(source);
  p.on('close',code=>{console.log(arch,code,code===0?fs.statSync(dest).size:'failed'); if(code!==0)process.exitCode=1;});
}
