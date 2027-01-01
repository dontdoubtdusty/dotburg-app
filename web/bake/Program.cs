// Draws Dotburg's letters with Windows and writes them to resources/xp-text.bin for the browser version.
Dotburg.XpText.Bake(args[0], @"C:\Windows\Fonts", ["tahoma", "tahomabd", .. args[1].Split(',').Except(["tahoma", "tahomabd"])]);
