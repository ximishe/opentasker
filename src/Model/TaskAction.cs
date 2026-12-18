using System;

namespace OpenTasker.Model
{
    public enum ActionType
    {
        MouseMove = 0,
        MouseDown = 1,
        MouseUp = 2,
        MouseWheel = 3,
        KeyDown = 4,
        KeyUp = 5
    }

    public enum MouseButtonType
    {
        None = 0,
        Left = 1,
        Right = 2,
        Middle = 3,
        XButton1 = 4,
        XButton2 = 5
    }

    /// <summary>
    /// Reprezentuje pojedynczą akcję myszy lub klawiatury wraz z opóźnieniem w ms.
    /// Jeśli HasCoordinates == false, kliknięcie wykonuje się w bieżącej pozycji kursora
    /// (nie ściąga myszki podczas odtwarzania).
    /// </summary>
    public class TaskAction
    {
        public ActionType Type { get; set; }
        public int DelayMs { get; set; }

        // Czy akcja ma wymuszać pozycję kursora na ekranie
        public bool HasCoordinates { get; set; }

        // Współrzędne myszy
        public int X { get; set; }
        public int Y { get; set; }
        public MouseButtonType Button { get; set; }
        public int WheelDelta { get; set; }

        // Klawiatura
        public int KeyCode { get; set; }
        public string KeyName { get; set; }
        public bool IsExtended { get; set; }

        public TaskAction()
        {
            HasCoordinates = false;
        }

        public static TaskAction CreateMouseMove(int delayMs, int x, int y)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.MouseMove;
            a.DelayMs = delayMs;
            a.X = x;
            a.Y = y;
            a.HasCoordinates = true;
            return a;
        }

        public static TaskAction CreateMouseDown(int delayMs, int x, int y, MouseButtonType button, bool hasCoordinates)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.MouseDown;
            a.DelayMs = delayMs;
            a.X = x;
            a.Y = y;
            a.Button = button;
            a.HasCoordinates = hasCoordinates;
            return a;
        }

        public static TaskAction CreateMouseDown(int delayMs, int x, int y, MouseButtonType button)
        {
            return CreateMouseDown(delayMs, x, y, button, true);
        }

        public static TaskAction CreateMouseUp(int delayMs, int x, int y, MouseButtonType button, bool hasCoordinates)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.MouseUp;
            a.DelayMs = delayMs;
            a.X = x;
            a.Y = y;
            a.Button = button;
            a.HasCoordinates = hasCoordinates;
            return a;
        }

        public static TaskAction CreateMouseUp(int delayMs, int x, int y, MouseButtonType button)
        {
            return CreateMouseUp(delayMs, x, y, button, true);
        }

        public static TaskAction CreateMouseWheel(int delayMs, int x, int y, int delta)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.MouseWheel;
            a.DelayMs = delayMs;
            a.X = x;
            a.Y = y;
            a.WheelDelta = delta;
            a.HasCoordinates = false;
            return a;
        }

        public static TaskAction CreateKeyDown(int delayMs, int keyCode, string keyName, bool isExtended)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.KeyDown;
            a.DelayMs = delayMs;
            a.KeyCode = keyCode;
            a.KeyName = keyName;
            a.IsExtended = isExtended;
            a.HasCoordinates = false;
            return a;
        }

        public static TaskAction CreateKeyUp(int delayMs, int keyCode, string keyName, bool isExtended)
        {
            TaskAction a = new TaskAction();
            a.Type = ActionType.KeyUp;
            a.DelayMs = delayMs;
            a.KeyCode = keyCode;
            a.KeyName = keyName;
            a.IsExtended = isExtended;
            a.HasCoordinates = false;
            return a;
        }
    }
}
