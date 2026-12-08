using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Считывает ввод игрока за кадр (старый Input Manager).</summary>
    public sealed class PlayerInputReader
    {
        /// <summary>Горизонтальное направление: -1, 0 или 1.</summary>
        public float Horizontal { get; private set; }
        /// <summary>Прыжок нажат в этом кадре.</summary>
        public bool JumpPressed { get; private set; }
        /// <summary>Кнопка прыжка отпущена в этом кадре.</summary>
        public bool JumpReleased { get; private set; }
        /// <summary>Перекат нажат в этом кадре.</summary>
        public bool RollPressed { get; private set; }
        /// <summary>Атака нажата в этом кадре.</summary>
        public bool AttackPressed { get; private set; }
        /// <summary>Особая способность нажата в этом кадре.</summary>
        public bool AbilityPressed { get; private set; }

        /// <summary>Обновляет состояние ввода; вызывать один раз в Update.</summary>
        public void Read()
        {
            float h = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            Horizontal = h;

            JumpPressed = Input.GetKeyDown(KeyCode.Space);
            JumpReleased = Input.GetKeyUp(KeyCode.Space);
            RollPressed = Input.GetKeyDown(KeyCode.LeftShift);
            AttackPressed = Input.GetMouseButtonDown(0);
            AbilityPressed = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q);
        }
    }
}
