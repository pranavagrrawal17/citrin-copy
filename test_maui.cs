using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using System.IO;
using System;

public class Test
{
    public void Run()
    {
        Stream s = new MemoryStream();
        Microsoft.Maui.Graphics.IImage img = PlatformImage.FromStream(s);
        var down = img.Downsize(600, true);
        down.Save(s);
    }
}
