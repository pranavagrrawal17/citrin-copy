using System;
using System.Reflection;

class Program {
    static void Main() {
        var asm = Assembly.LoadFrom("src/Citrine.Mobile/obj/Debug/net10.0-android/Citrine.Mobile.dll");
        // No, we need to load the Plugin.Firebase assembly
    }
}
