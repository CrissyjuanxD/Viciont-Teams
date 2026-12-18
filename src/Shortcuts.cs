using System;

namespace ViciontTems
{
    [Flags]
    internal enum Mod { Ctrl = 1, Shift = 2, Alt = 4, Win = 8 }

    internal sealed class Shortcut
    {
        const Mod CS = Mod.Ctrl | Mod.Shift;
        const Mod AS = Mod.Alt | Mod.Shift;

        public readonly Mod Modifiers;
        public readonly int Key;
        public readonly string Combination, Action;
        public readonly bool Default;

        Shortcut(Mod mods, int key, string action, bool initial = false)
        {
            Modifiers = mods;
            Key = key;
            Action = action;
            Default = initial;
            Combination = ((mods & Mod.Win) != 0 ? "Windows + " : "") +
                          ((mods & Mod.Ctrl) != 0 ? "Ctrl + " : "") +
                          ((mods & Mod.Alt) != 0 ? "Alt + " : "") +
                          ((mods & Mod.Shift) != 0 ? "Shift + " : "") + KeyName(key);
        }

        static string KeyName(int key)
        {
            switch (key)
            {
                case 0x20: return "Espacio";
                case 0x25: return "Izquierda";
                case 0x26: return "Arriba";
                case 0x27: return "Derecha";
                case 0x28: return "Abajo";
                case 0x79: return "F10";
                case 0xBB: return "Más (+)";
                case 0xBD: return "Menos (−)";
                default: return ((char)key).ToString();
            }
        }

        // Solo combinaciones de la aplicación de escritorio. F11 es una tecla individual.
        public static readonly Shortcut[] All = {
            new Shortcut(CS, 'M', "Activar o silenciar el micrófono", true),
            new Shortcut(Mod.Ctrl, ' ', "Activar el micrófono mientras se pulsa", true),
            new Shortcut(Mod.Win | Mod.Alt, 'K', "Controlar el micrófono desde Windows", true),
            new Shortcut(CS, 'O', "Encender o apagar la cámara", true),
            new Shortcut(CS, 'H', "Colgar la llamada", true),
            new Shortcut(CS, 'U', "Activar o silenciar el altavoz"),
            new Shortcut(CS, 'K', "Levantar o bajar la mano"),
            new Shortcut(CS, 'L', "Anunciar las manos levantadas"),
            new Shortcut(CS, 'E', "Mostrar u ocultar el panel para compartir"),
            new Shortcut(CS, ' ', "Ir a la barra de contenido compartido"),
            new Shortcut(CS, 'A', "Aceptar vídeo o pantalla compartida"),
            new Shortcut(CS, 'S', "Aceptar una llamada de audio"),
            new Shortcut(CS, 'D', "Rechazar llamada o pantalla compartida"),
            new Shortcut(AS, 'A', "Iniciar una llamada de audio"),
            new Shortcut(AS, 'V', "Iniciar una videollamada"),
            new Shortcut(CS, 'Y', "Admitir a alguien desde la sala de espera"),
            new Shortcut(CS, 'J', "Unirse desde una notificación"),
            new Shortcut(CS, 'R', "Abrir el chat desde una notificación"),
            new Shortcut(AS, 'J', "Unirse desde los detalles de la reunión"),
            new Shortcut(AS, 0xBB, "Acercar el contenido compartido"),
            new Shortcut(AS, 0xBD, "Alejar el contenido compartido"),
            new Shortcut(AS, '0', "Restablecer el zoom"),
            new Shortcut(AS, 0x25, "Mover el contenido a la izquierda"),
            new Shortcut(AS, 0x27, "Mover el contenido a la derecha"),
            new Shortcut(AS, 0x26, "Mover el contenido hacia arriba"),
            new Shortcut(AS, 0x28, "Mover el contenido hacia abajo"),
            new Shortcut(Mod.Alt, 'N', "Programar una reunión"),
            new Shortcut(Mod.Alt, 0x79, "Ir a la barra de herramientas de edición"),
            new Shortcut(Mod.Ctrl, 'S', "Guardar o enviar una convocatoria"),
            new Shortcut(AS, 'S', "Ir al horario sugerido")
        };
    }

    internal sealed class KeyFilter
    {
        // Un bit por conjunto EXACTO de modificadores. No se guardan teclas escritas.
        readonly int[] masks = new int[256];
        readonly bool[] suppressed = new bool[256];

        public void Configure(bool[] selected)
        {
            Array.Clear(masks, 0, masks.Length);
            for (int i = 0; i < Shortcut.All.Length; i++)
            {
                Shortcut s = Shortcut.All[i];
                if (selected[i]) masks[s.Key] |= 1 << (int)s.Modifiers;
            }
        }

        public bool Candidate(int key)
        {
            return (uint)key < masks.Length && (masks[key] != 0 || suppressed[key]);
        }

        public bool Block(int key, bool up, Mod mods, bool wasDown)
        {
            // Si se bloqueó la primera bajada, consumir también sus repeticiones
            // y la subida, aunque se suelte Ctrl antes o se desmarque el atajo.
            if (suppressed[key])
            {
                if (up) suppressed[key] = false;
                return true;
            }
            if (up || (masks[key] & (1 << (int)mods)) == 0) return false;
            // Si ya se entregó una bajada al juego, debe recibir la subida.
            if (!wasDown) suppressed[key] = true;
            return true;
        }

        public void Reset() { Array.Clear(suppressed, 0, suppressed.Length); }
    }
}
