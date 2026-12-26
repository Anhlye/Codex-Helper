using System;
using System.Diagnostics;
using System.IO;
class CheckHapp {
    static void Must(bool ok,string name) {
        if(!ok) throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    public static void Main(){
        var e=new HappLink.Edge();
        Must(!e.Observe(false) && e.Observe(true) && !e.Observe(true) && !e.Observe(false) && e.Observe(true),"enter, no repeat, leave, return");
        int count=0;
        Action stub=delegate { count++; };
        var gate=new HappLink.Gate();
        gate.Sample(false,0,stub);
        Must(gate.State==1 && count==0,"monitoring does not turn VPN on");
        gate.Request(17,100); gate.Sample(false,200,stub); gate.Sample(false,600,stub);
        Must(gate.State==2 && gate.Ready==0 && count==1,"wait for VPN and connect once");
        gate.Sample(true,700,stub);
        Must(gate.State==2 && gate.Ready==0,"wait for stable connection");
        gate.Sample(true,1350,stub);
        Must(gate.State==3 && gate.Ready==17,"open only after tunnel appears");
        gate.Request(18,2000);
        Must(gate.Ready==0,"no stale acknowledgement");
        gate.Sample(true,2050,stub);
        Must(gate.State==3 && gate.Ready==18 && count==1,"verify active VPN without reconnecting");
        gate.Sample(false,2400,stub);
        Must(gate.State==1 && gate.Ready==0,"disconnect reflected");
        gate.Request(19,3000);gate.Sample(false,3001,stub);gate.Sample(false,23001,stub);
        Must(gate.State==4 && gate.Ready==0 && gate.Failed==19 && count==2,"timeout blocks launch");
        gate.Sample(true,24000,stub);
        Must(gate.Ready==0,"late connection does not reopen ChatGPT");
        gate.Request(20,25000);
        gate.Sample(false,25001,delegate{throw new System.IO.FileNotFoundException();});
        Must(gate.State==4 && gate.Failed==20 && gate.Ready==0,"missing Happ");
        gate.Request(21,26000);gate.Cancel();gate.Sample(true,26100,stub);
        Must(gate.Ready==0 && gate.Failed==21,"toggle cancels pending opening");
        var info=HappLink.StartInfo();
        Must(info.Arguments=="happ://connect" && !info.UseShellExecute && info.CreateNoWindow, "direct launch, no shell");
    }
}
