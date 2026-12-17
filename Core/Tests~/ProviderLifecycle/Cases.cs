using System;
using System.Linq;
class Cases {
    static int passed,failed,assertions;
    static void Check(bool ok,string message){assertions++;if(!ok)throw new Exception(message);}
    static void Hidden(string format){var v=Trace.Last(format);Check(!v.Visible,format+" is visible");Check(v.Shows==0,format+" received unsolicited Show");}
    static void Visible(string format){Check(Trace.Last(format).Visible,format+" lost requested visibility");}
    static void Run(string name,Func<IProbe> make,Action<IProbe> test){
        Trace.Reset();IProbe p=null;
        try{p=make();test(p);passed++;Console.WriteLine("PASS "+name);}
        catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e.Message);}
        finally{p?.Dispose();Trace.Pending.Clear();Trace.Retry.Clear();}
    }
    static void Suite(string provider,Func<IProbe> make){
        Run(provider+" / fresh startup hidden incl loaded callback",make,p=>{p.Begin(true);Hidden("Banner");Hidden("MRec");Trace.Drain();Hidden("Banner");Hidden("MRec");});
        Run(provider+" / shown banner survives repeated rotation",make,p=>{
            p.Begin(true);p.ShowBanner();p.ShowMRec();Trace.Drain();
            var mrec=Trace.Last("MRec");
            for(int i=0;i<3;i++){var old=Trace.Last("Banner");Trace.Width+=100;p.RefreshBanner();Check(old.Destroyed,"rotation did not destroy old banner");Visible("Banner");Trace.Drain();Visible("Banner");Check(p.Wanted,"rotation cleared Show intent");Check(ReferenceEquals(mrec,Trace.Last("MRec")),"banner rotation recreated MRec");Visible("MRec");}
        });
        Run(provider+" / Hide then rotation stays hidden",make,p=>{p.Begin(true);p.ShowBanner();p.HideBanner();p.RefreshBanner();Trace.Drain();Hidden("Banner");Check(!p.Wanted,"Hide kept intent");});
        Run(provider+" / Dispose clears initialized Show intent",make,p=>{p.Begin(true);p.ShowBanner();p.Dispose();Check(!p.Wanted,"bannerShown survived Dispose");Check(!p.Active,"Dispose left initialized");});
        Run(provider+" / Show Dispose reinit has no unsolicited Show",make,p=>{
            p.Begin(true);p.ShowBanner();p.ShowMRec();var old=Trace.Views.ToArray();p.Dispose();p.Dispose();
            Check(old.All(v=>v.Destroyed),"Dispose left native view alive");
            p.Begin(true);Hidden("Banner");Hidden("MRec");Trace.Drain();Hidden("Banner");Hidden("MRec");
            p.RefreshBanner();Hidden("Banner");Trace.Drain();Hidden("Banner");
            p.ShowBanner();p.ShowMRec();Trace.Drain();Visible("Banner");Visible("MRec");
        });
        Run(provider+" / cold Show Dispose reinit stays hidden",make,p=>{p.ShowBanner();p.ShowMRec();p.Dispose();p.Dispose();p.Begin(true);p.RefreshBanner();Trace.Drain();Hidden("Banner");Hidden("MRec");Check(!p.Wanted,"preinit intent leaked");});
        Run(provider+" / partial init Show Dispose reinit stays hidden",make,p=>{p.Begin(false);p.ShowBanner();p.Dispose();p.Begin(true);p.RefreshBanner();Trace.Drain();Hidden("Banner");Hidden("MRec");Check(!p.Wanted,"partial-init intent leaked");});
        Run(provider+" / MRec Show Dispose reinit independently hidden",make,p=>{
            p.Begin(true);p.ShowMRec();Visible("MRec");var old=Trace.Last("MRec");p.Dispose();Check(old.Destroyed,"MRec not destroyed");p.Begin(true);Trace.Drain();Hidden("MRec");p.RefreshBanner();Hidden("MRec");
        });
        Run(provider+" / MRec Show Hide leaves banner independent",make,p=>{p.Begin(true);p.ShowBanner();p.ShowMRec();p.HideMRec();Trace.Drain();Visible("Banner");Check(!Trace.Last("MRec").Visible,"MRec Hide lost");p.RefreshBanner();Trace.Drain();Visible("Banner");Check(!Trace.Last("MRec").Visible,"rotation showed hidden MRec");});
        Run(provider+" / repeated reuse and new explicit Show",make,p=>{
            for(int i=0;i<3;i++){p.Begin(true);p.RefreshBanner();Trace.Drain();Hidden("Banner");Hidden("MRec");p.ShowBanner();p.ShowMRec();Trace.Drain();Visible("Banner");Visible("MRec");p.Dispose();Check(Trace.Views.All(v=>v.Destroyed),"old view alive after cycle "+i);}
        });
    }
    static int Main(){
        Suite("AdMob",()=>new RiseOn.Ads.AdMob.AdMobMediation());
        Suite("LevelPlay",()=>new RiseOn.Ads.LevelPlay.LevelPlayMediation());
        Suite("MAX",()=>new RiseOn.Ads.Max.MaxMediation());
        Run("AdMob / SDK retry keeps same-lifetime Show incl MRec",()=>new RiseOn.Ads.AdMob.AdMobMediation(),p=>{
            p.Begin(true);p.ShowBanner();p.ShowMRec();Trace.Drain();
            var old=Trace.Views.ToArray();foreach(var v in old)((GoogleMobileAds.Api.BannerView)v).Fail();Trace.Drain();
            Check(Trace.Retry.Count==2,"did not schedule both retries");var retries=Trace.Retry.ToArray();Trace.Retry.Clear();foreach(var retry in retries)retry();
            Trace.Drain();Visible("Banner");Visible("MRec");Check(old.All(v=>v.Destroyed),"retry left view alive");
        });
        Run("AdMob / queued old load and retry cannot show new lifetime",()=>new RiseOn.Ads.AdMob.AdMobMediation(),p=>{
            p.Begin(true);p.ShowBanner();p.ShowMRec();foreach(var v in Trace.Views.ToArray())((GoogleMobileAds.Api.BannerView)v).Fail();Trace.Drain();
            var retries=Trace.Retry.ToArray();Trace.Retry.Clear();foreach(var retry in retries)retry();
            int n=Trace.Views.Count;p.Dispose();p.Begin(true);Trace.Drain();
            foreach(var retry in retries)retry();Check(Trace.Views.Count==n+2,"disposed slot retry created extra view");Hidden("Banner");Hidden("MRec");
        });
        Console.WriteLine("TOTAL "+passed+" passed / "+failed+" failed / "+assertions+" assertions");
        return failed==0?0:1;
    }
}