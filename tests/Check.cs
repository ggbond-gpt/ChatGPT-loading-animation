using System;
using System.Windows.Input;
class Checks {
    static int count;
    static void Expect(bool state){if(!state)throw new Exception("case "+(count+1)); count++;}
    static void Main(){
        foreach(double d in new[]{1.0,3,5.5,7.8,10.499})Expect(!SnowCrystal.Complete(true,false,d,(long)(d*1000)+250));
        Expect(SnowCrystal.Complete(true,false,10.5,10600));
        Expect(!SnowCrystal.Complete(false,false,10.5,10600));
        Expect(!SnowCrystal.Complete(false,true,11,29000));
        Expect(SnowCrystal.Complete(true,true,11,29000));
        Expect(SnowCrystal.Complete(false,true,11,45000));
        Expect(SnowCrystal.SkipKey(Key.Escape));
        Expect(SnowCrystal.SkipKey(Key.Space));
        Expect(!SnowCrystal.SkipKey(Key.M));
        Expect(SnowCrystal.Supported("OpenAI.Codex_2p2nqsd0c76g0!App"));
        Expect(SnowCrystal.Supported("OpenAI.ChatGPT-Desktop_2p2nqsd0c76g0!ChatGPT"));
        Expect(!SnowCrystal.Supported("OpenAI.Codex_2p2nqsd0c76g0!Other"));
        Expect(!SnowCrystal.Supported("ChatGPT_Unknown!App"));
        Expect(!SnowCrystal.Supported(null));
        Console.WriteLine(count+" checks passed");
    }
}
