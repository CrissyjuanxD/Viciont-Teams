using System;
using System.IO;
using ViciontTems;

internal static class Tests
{
    static int checks;

    static void Check(bool value, string reason)
    {
        if (!value) throw new Exception(reason);
        checks++;
    }

    static bool Block(KeyFilter f, int key, bool up, Mod mods, bool down = false)
    {
        return f.Candidate(key) && f.Block(key, up, mods, down);
    }

    static void Main()
    {
        var settings = new Settings();
        var filter = new KeyFilter();
        Check(Shortcut.All.Length == 30, "Catálogo");
        Check(Array.FindAll(settings.Selected, b => b).Length == 5, "Selección inicial");
        filter.Configure(settings.Selected);
        const Mod cs = Mod.Ctrl | Mod.Shift;
        Check(Block(filter, 'M', false, cs), "Micrófono");
        Check(Block(filter, 'O', false, cs), "Cámara");
        Check(Block(filter, 'H', false, cs), "Colgar");
        Check(Block(filter, 'K', false, Mod.Win | Mod.Alt), "Windows");
        Check(!Block(filter, ' ', false, cs), "Modificador adicional");
        Check(Block(filter, ' ', false, Mod.Ctrl), "Hablar");
        Check(Block(filter, ' ', false, 0), "Repetición tras soltar Ctrl");
        Check(Block(filter, ' ', true, 0), "Soltar Espacio al final");
        Check(!Block(filter, ' ', false, 0), "Espacio individual");
        Check(!Block(filter, ' ', true, 0), "Soltar Espacio individual");
        Array.Clear(settings.Selected, 0, settings.Selected.Length);
        filter.Configure(settings.Selected);
        Check(Block(filter, 'M', true, 0), "Cambio de selección con tecla pulsada");
        Check(!Block(filter, 'M', false, cs), "Desmarcada");
        filter.Reset();

        for (int i = 0; i < Shortcut.All.Length; ++i)
        {
            Shortcut s = Shortcut.All[i];
            settings.Selected[i] = true;
            filter.Configure(settings.Selected);
            for (int key = 0; key < 256; key++)
            for (int mods = 0; mods < 16; mods++)
            {
                bool expected = key == s.Key && mods == (int)s.Modifiers;
                Check(Block(filter, key, false, (Mod)mods) == expected, s.Combination);
                Check(Block(filter, key, true, 0) == expected, s.Combination);
            }
            Check(!Block(filter, s.Key, false, 0), "Tecla pulsada antes del modificador");
            Check(Block(filter, s.Key, false, s.Modifiers, true), "Repetición con modificadores");
            Check(!Block(filter, s.Key, true, 0), "Liberación necesaria para el juego");
            settings.Selected[i] = false;
        }

        for (int i = 0; i < settings.Selected.Length; i++) settings.Selected[i] = true;
        filter.Configure(settings.Selected);
        foreach (Shortcut s in Shortcut.All)
        {
            Check(Block(filter, s.Key, false, s.Modifiers), "Marcar todos");
            Check(Block(filter, s.Key, true, s.Modifiers), "Soltar antes de los modificadores");
        }
        foreach (int key in new[] { -1, 256, 0x10, 0x11, 0x12, 0x5B, 0x5C, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x7A })
            Check(!filter.Candidate(key), "Modificador, F11 o tecla desconocida");

        string dir = Path.Combine(Path.GetTempPath(), "ViciontTests-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, "ajustes.ini");
        try
        {
            Check(Settings.Read(path).Enabled, "Archivo nuevo");
            Settings.Write(path, settings.Serialize());
            Check(Settings.Read(path).Serialize() == settings.Serialize(), "Primera escritura");
            settings.Enabled = false;
            for (int i = 0; i < settings.Selected.Length; ++i) settings.Selected[i] = i % 2 == 0;
            Settings.Write(path, settings.Serialize());
            File.AppendAllText(path, "Desconocida=1\nActiva=error\n");
            Check(Settings.Read(path).Serialize() == settings.Serialize(), "Reemplazo y lectura");
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        Console.WriteLine("Comprobaciones correctas: " + checks);
    }
}
