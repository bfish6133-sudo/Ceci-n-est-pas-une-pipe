using UnityEngine;
using UnityEngine.InputSystem;

namespace Pipe.Prototype
{
    public sealed class PrototypeGame : MonoBehaviour
    {
        [SerializeField] private HumanController human;
        [SerializeField] private SnakeController snake;
        [SerializeField] private EmbodiedCamera view;
        [SerializeField] private GameObject humanModel;
        [SerializeField] private GameObject snakeModel;

        private string message;
        private float messageUntil;
        private GUIStyle heading;
        private GUIStyle caption;

        public bool IsSnake { get; private set; }

        public void Configure(HumanController humanController, SnakeController snakeController,
            EmbodiedCamera cameraRig, GameObject humanVisual, GameObject snakeVisual)
        {
            human = humanController;
            snake = snakeController;
            view = cameraRig;
            humanModel = humanVisual;
            snakeModel = snakeVisual;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Tick(Vector2.zero, false, Mathf.Min(Time.deltaTime, .05f));
                return;
            }

            if (keyboard.qKey.wasPressedThisFrame)
                SwitchBody();

            float horizontal = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
            float vertical = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            Tick(new Vector2(horizontal, vertical), keyboard.spaceKey.wasPressedThisFrame,
                Mathf.Min(Time.deltaTime, .05f));
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        public void Tick(Vector2 movement, bool jump, float deltaTime)
        {
            if (IsSnake)
                snake.Step(movement, deltaTime, human, view);
            else
                human.Step(movement.x, jump, deltaTime, view);
        }

        public bool SwitchBody()
        {
            if (IsSnake)
            {
                if (!human.RoomAt(transform.position))
                {
                    ShowMessage("No room to stand here");
                    return false;
                }
                snake.Detach();
                human.SetActiveBody(true);
            }
            else if (!snake.TryAttach(human, view))
            {
                ShowMessage("Move closer to a grip surface");
                return false;
            }

            IsSnake = !IsSnake;
            humanModel.SetActive(!IsSnake);
            snakeModel.SetActive(IsSnake);
            messageUntil = 0f;
            return true;
        }

        private void ShowMessage(string value)
        {
            message = value;
            messageUntil = Time.unscaledTime + 1.8f;
        }

        private void OnGUI()
        {
            heading ??= new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
            caption ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            Color previous = GUI.color;
            GUI.color = new Color(.055f, .075f, .09f, .9f);
            GUI.DrawTexture(new Rect(18f, 18f, 250f, 68f), Texture2D.whiteTexture);
            GUI.color = IsSnake ? new Color(.58f, .92f, .76f) : new Color(.99f, .80f, .49f);
            GUI.Label(new Rect(30f, 23f, 220f, 31f), IsSnake ? "SNAKE" : "HUMAN", heading);
            GUI.color = Color.white;
            string controls = IsSnake ? "W A S D   Crawl         Q   Switch" : "A D   Move    Space   Jump    Q   Switch";
            GUI.Label(new Rect(30f, 55f, 234f, 24f), controls, caption);
            if (Time.unscaledTime < messageUntil)
            {
                GUI.color = new Color(.055f, .075f, .09f, .9f);
                GUI.DrawTexture(new Rect(18f, 91f, 250f, 28f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(30f, 93f, 234f, 24f), message, caption);
            }
            GUI.color = previous;
        }
    }
}
