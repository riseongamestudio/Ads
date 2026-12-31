using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Ads;

public interface IProbe : IDisposable {
    void Begin(bool completed); bool Wanted {get;} bool Active {get;}
    void ShowBanner(); void HideBanner(); void RefreshBanner(); void ShowMRec(); void HideMRec();
}
public class View {
    public readonly string Provider, Format;
    public bool Visible, Destroyed;
    public int Shows;
    public View(string format) {Provider=Trace.Provider; Format=format; Trace.Views.Add(this);}
    public void Show(){Shows++;Visible=true;}
    public void Hide(){Visible=false;}
    public void Destroy(){Destroyed=true;Visible=false;}
}
public static class Trace {
    public static string Provider;
    public static int Width=400;
    public static readonly List<View> Views=new();
    public static readonly Queue<Action> Pending=new();
    public static readonly List<Action> Retry=new();
    public static View Last(string format)=>Views.Last(v=>v.Format==format);
    public static void Drain(){int budget=1000;while(Pending.Count>0){if(--budget==0)throw new Exception("callback loop");Pending.Dequeue()();}}
    public static void Reset(){Views.Clear();Pending.Clear();Retry.Clear();Width=400;}
}
public class Context:IAdMediationContext {
    public AdFormatSettings Formats {get;}=new();
    public void ReportBannerHeight(float? h){}
    public void ReportLoaded(in LoadedAd ad){}
    public void ReportLoadFailed(AdFormat f,RiseOn.Core.ResultError e){}
}
namespace RiseOn.Core {public class ResultError{public ResultError(string operation,string message,string vendorDomain=null,string vendorCode=null){}}}
namespace Sirenix.OdinInspector {}
namespace Cysharp.Threading.Tasks {public static class UniTask {public static void Post(Action a)=>Trace.Pending.Enqueue(a);}}
namespace UnityEngine {
    public class SerializeField:Attribute {}
    public enum RuntimePlatform{Android,IPhonePlayer,WindowsEditor}
    public static class Application{public static RuntimePlatform platform=RuntimePlatform.Android;}
    public static class Mathf{public static float Floor(float n)=>(float)Math.Floor(n);}
    public static class Debug{public static void LogError(string s){throw new Exception(s);}}
}
namespace RiseOn.Ads {
    public class AdUnitTestAttribute:Attribute{public AdUnitTestAttribute(string a,string b){}}
    public class AdFormatSectionAttribute:Attribute{public AdFormatSectionAttribute(string a,string b){}}
    public struct AdUnitId{public bool IsEmpty=>false;public string Value=>"test-unit";}
    public readonly struct LoadedAd{public LoadedAd(AdFormat f,string m,string n,string id){}}
    public enum AdFormat{Banner,MRec,Interstitial,Rewarded,RewardedInterstitial,AppOpen,NativeInFeed,NativeMRec,NativeCollapsible,NativeInterstitial,NativeAppOpen,NativeEndCard}
    public enum AdScreenPosition{TopLeft,Top,TopRight,Center,BottomLeft,Bottom,BottomRight}
    public interface IAdMediationContext{AdFormatSettings Formats{get;}void ReportBannerHeight(float? h);void ReportLoaded(in LoadedAd ad);void ReportLoadFailed(AdFormat f,RiseOn.Core.ResultError e);}
    public class AdFormatSettings{public BannerSettings Banner=new();public MRecSettings MRec=new();}
    public class BannerSettings{public bool Adaptive=true;public AdScreenPosition Position=AdScreenPosition.Bottom;}
    public class MRecSettings{public AdScreenPosition Position=AdScreenPosition.Top;}
    public static class BannerViewport{public static float PixelsPerUnit=>2;public static Func<float> NativePixelsPerUnit=()=>2;public static int SafeWidth(float s)=>Trace.Width;public static float HeightInPixels(float h)=>h*PixelsPerUnit;}
}
namespace GoogleMobileAds.Api {
    public class AdRequest{}
    public class ResponseInfo{public AdapterResponseInfo GetLoadedAdapterResponseInfo()=>new();public string GetResponseId()=>"response-id";}
    public class AdapterResponseInfo{public string AdSourceName=>"Test network";}
    public class AdValue{}
    public class LoadAdError{public int GetCode()=>1;public string GetMessage()=>"load failure";}
    public class AdSize{
        public string Kind="Banner";
        public static AdSize Banner=new(),MediumRectangle=new(){Kind="MRec"};
        public static AdSize GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(int w)=>new();
    }
    public enum AdPosition{TopLeft,Top,TopRight,Center,BottomLeft,Bottom,BottomRight}
    public class BannerView:View {
        public event Action OnBannerAdLoaded;public event Action<LoadAdError> OnBannerAdLoadFailed;public event Action<AdValue> OnAdPaid;
        public BannerView(string u,AdSize s,AdPosition p):base(s.Kind){}
        public float GetHeightInPixels()=>100;
        public ResponseInfo GetResponseInfo()=>new();
        public void LoadAd(AdRequest r){Visible=true;Trace.Pending.Enqueue(()=>{if(!Destroyed)Visible=true;OnBannerAdLoaded?.Invoke();});}
        public void Fail()=>OnBannerAdLoadFailed?.Invoke(new());
    }
}
namespace Unity.Services.LevelPlay {
    public enum LevelPlayBannerPosition{TopLeft,TopCenter,TopRight,Center,BottomLeft,BottomCenter,BottomRight}
    public class LevelPlayAdSize {
        public string Kind="Banner";public float Height=>50;
        public static LevelPlayAdSize BANNER=new(),MEDIUM_RECTANGLE=new(){Kind="MRec"};
        public static LevelPlayAdSize CreateAdaptiveAdSize(int w)=>new();
    }
    public class AdInfo{public string AdNetwork,CreativeId;}
    public class ErrorInfo{public int ErrorCode;public string ErrorMessage;}
    public class Impression{public string AdNetwork,MediationAdUnitId;public double? Revenue;}
    public class LevelPlayBannerAd:View {
        public class Config {
            public LevelPlayAdSize Size;public bool DisplayOnLoad=true;
            public class Builder {
                private readonly Config config=new();
                public void SetSize(LevelPlayAdSize s){config.Size=s;}
                public void SetPosition(LevelPlayBannerPosition p){}
                public void SetDisplayOnLoad(bool b){config.DisplayOnLoad=b;}
                public void SetRespectSafeArea(bool b){}
                public Config Build()=>config;
            }
        }
        private readonly Config config;
        public event Action<AdInfo> OnAdLoaded;public event Action<ErrorInfo> OnAdLoadFailed;public event Action<Impression> OnAdImpressionDataReady;
        public LevelPlayBannerAd(string id,Config c):base(c.Size.Kind){config=c;}
        public void LoadAd(){Visible=config.DisplayOnLoad;Trace.Pending.Enqueue(()=>OnAdLoaded?.Invoke(new()));}
        public void ShowAd()=>Show();public void HideAd()=>Hide();public void DestroyAd()=>Destroy();
    }
    public class LevelPlayFullScreenAd {
        public static LevelPlayFullScreenAd Create(string s,bool b,object e)=>new();
        public void Load(){} public void Destroy(){}
    }
}
public class MaxSdkBase {
    public enum AdViewPosition{TopLeft,TopCenter,TopRight,Centered,BottomLeft,BottomCenter,BottomRight}
    public class AdViewConfiguration{public bool IsAdaptive;public AdViewConfiguration(AdViewPosition p){}}
}
public static class MaxSdkUtils {
    public static bool IsTablet()=>false;public static float GetScreenDensity()=>2;public static float GetAdaptiveBannerHeight(int w)=>50;
}
public static class MaxSdk {
    public static void SetBannerWidth(string id,int width){}
    public static void CreateBanner(string id,MaxSdkBase.AdViewConfiguration c){new View("Banner"){Visible=true};}
    public static void DestroyBanner(string id)=>Trace.Last("Banner").Destroy();
    public static void ShowBanner(string id)=>Trace.Last("Banner").Show();
    public static void HideBanner(string id)=>Trace.Last("Banner").Hide();
    public static void CreateMRec(string id,MaxSdkBase.AdViewConfiguration c){new View("MRec"){Visible=true};}
    public static void DestroyMRec(string id)=>Trace.Last("MRec").Destroy();
    public static void ShowMRec(string id)=>Trace.Last("MRec").Show();
    public static void HideMRec(string id)=>Trace.Last("MRec").Hide();
}
public static class MaxSdkCallbacks {
    public static class Banner{public static event Action OnAdLoadedEvent,OnAdLoadFailedEvent,OnAdRevenuePaidEvent;}
    public static class MRec{public static event Action OnAdLoadedEvent,OnAdLoadFailedEvent,OnAdRevenuePaidEvent;}
    public static class Interstitial{public static event Action OnAdLoadedEvent,OnAdLoadFailedEvent,OnAdDisplayedEvent,OnAdDisplayFailedEvent,OnAdHiddenEvent,OnAdRevenuePaidEvent;}
    public static class Rewarded{public static event Action OnAdLoadedEvent,OnAdLoadFailedEvent,OnAdDisplayedEvent,OnAdDisplayFailedEvent,OnAdHiddenEvent,OnAdRevenuePaidEvent,OnAdReceivedRewardEvent;}
    public static class AppOpen{public static event Action OnAdLoadedEvent,OnAdLoadFailedEvent,OnAdDisplayedEvent,OnAdDisplayFailedEvent,OnAdHiddenEvent,OnAdRevenuePaidEvent;}
}