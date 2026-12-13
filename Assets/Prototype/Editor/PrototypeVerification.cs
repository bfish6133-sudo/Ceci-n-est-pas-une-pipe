using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace Pipe.Prototype.Editor
{
    public static class PrototypeVerification
    {
        private const string Pending = "Pipe.Prototype.VerificationPending";
        private const float Step = .01f;

        // Run with -executeMethod and without -quit. The check exits after entering Play Mode.
        public static void Begin()
        {
            EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Listen()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                    EditorApplication.delayCall += Run;
            };
        }

        private static void Run()
        {
            SessionState.EraseBool(Pending);
            try
            {
                VerifyGameplay();
                Debug.Log("PROTOTYPE 0.1 PASS: editable ProBuilder geometry, connected A–B–C route, human walking and jumping, "
                    + "restricted grip, bridge traversal and inversion, position-preserving switch, "
                    + "world gravity, tree climb, full orbit and retained yaw.");
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }

        private static void VerifyGameplay()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<PrototypeGame>();
            var view = UnityEngine.Object.FindAnyObjectByType<EmbodiedCamera>();
            var human = game.GetComponent<HumanController>();
            var snake = game.GetComponent<SnakeController>();
            Require(UnityEngine.Object.FindObjectsByType<ProBuilderMesh>().Length >= 15,
                "Expected editable ProBuilder geometry in the saved scene.");
            Require(Camera.main.orthographic, "Camera must be orthographic.");
            Require(Vector3.Dot(Physics.gravity.normalized, Vector3.down) > .999f, "Unexpected world gravity.");

            game.enabled = false;
            PutHumanAt(game, human, new Vector3(-13.8f, .76f, 0f));
            RunTicks(game, Vector2.zero, 20);
            Require(human.Grounded, "Human should settle on the area A floor.");
            Require(!game.SwitchBody(), "An unmarked ground position must not supply a grip.");
            Vector3 walkStart = game.transform.position;
            RunTicks(game, Vector2.right, 20);
            Require(game.transform.position.x > walkStart.x + .5f, "Human D should walk screen right.");
            Vector3 jumpStart = game.transform.position;
            game.Tick(Vector2.zero, true, Step);
            RunTicks(game, Vector2.zero, 14);
            Require(game.transform.position.y > jumpStart.y + .5f, "Human should jump against gravity.");

            PutHumanAt(game, human, new Vector3(-12.35f, .98f, 0f));
            Require(game.SwitchBody() && snake.CurrentSurface.Kind == GripSurface.Profile.Pad,
                "The limited area A surface should allow switching.");
            Vector3 snakeStart = game.transform.position;
            game.Tick(Vector2.zero, true, Step);
            Require(Vector3.Distance(game.transform.position, snakeStart) < .0001f, "Snake must not jump.");
            RunTicks(game, Vector2.right, 24);
            Require(game.transform.position.x > snakeStart.x + .4f, "Snake should move along the grip ramp.");
            Require(game.SwitchBody(), "Expected clearance to switch on the ramp.");

            PutHumanAt(game, human, new Vector3(-13f, .79f, 0f));
            RunTicks(game, Vector2.zero, 20);
            WalkToX(game, view, -10.55f);
            JumpToX(game, view, human, -8.55f, .78f);
            JumpToX(game, view, human, -6.55f, 1.60f);
            JumpToX(game, view, human, -4.65f, 2.42f);
            JumpToX(game, view, human, -3.02f, 3.26f);
            JumpToX(game, view, human, .64f, 3.94f);
            WalkToX(game, view, 6.35f);
            Require(game.SwitchBody() && snake.CurrentSurface.Kind == GripSurface.Profile.Bridge,
                "Bridge top should allow switching into snake form.");
            RunSmoothly(game, view, Vector2.right, 250);
            Require(Vector3.Dot(view.Up, Vector3.down) > .999f && game.transform.position.y < 2.25f,
                $"Expected the bridge underside and a 180° roll, got y={game.transform.position.y:F2}, up={view.Up}.");
            Vector3 release = game.transform.position;
            Vector3 invertedRight = view.Right;
            Require(game.SwitchBody(), "Human must fit under the bridge.");
            Require(Vector3.Distance(release, game.transform.position) < .0001f,
                "Releasing the bridge must retain the position.");
            Require(Vector3.Dot(view.Right, invertedRight) > .999f, "Human must inherit the bridge roll.");
            RunTicks(game, Vector2.zero, 65);
            Require(human.Grounded && game.transform.position.y < release.y - .45f
                && game.transform.position.y > .93f, "Human should fall onto the raised landing deck.");
            Vector3 invertedStart = game.transform.position;
            RunTicks(game, Vector2.right, 12);
            Require(Vector3.Dot(game.transform.position - invertedStart, view.Right) > .45f,
                "D must still move screen right while upside down.");
            invertedStart = game.transform.position;
            game.Tick(Vector2.zero, true, Step);
            RunTicks(game, Vector2.zero, 11);
            Vector3 jump = game.transform.position - invertedStart;
            Require(jump.y > .4f && Vector3.Dot(jump, view.Up) < -.4f,
                "An inverted jump must go up in the world and down in the frame.");

            RunTicks(game, Vector2.zero, 65);
            WalkToX(game, view, 11.90f);
            RunTicks(game, Vector2.zero, 35);
            JumpToX(game, view, human, 13.25f, 1.32f);
            WalkToX(game, view, 16.14f);
            RunTicks(game, Vector2.zero, 70);
            Require(game.SwitchBody() && snake.CurrentSurface.Kind == GripSurface.Profile.Trunk,
                "The vertical trunk should be reachable from the starting view.");
            Vector3 initialForward = view.Forward;
            Vector3 initialUp = view.Up;
            float startHeight = game.transform.position.y;
            RunTicks(game, Vector2.up, 24);
            Require(game.transform.position.y > startHeight + .5f && Vector3.Angle(view.Forward, initialForward) < .1f,
                "Climbing straight up the tree should not change the bearing.");
            RunSmoothly(game, view, Vector2.right, 55);
            Require(Vector3.Angle(view.Forward, initialForward) is > 87f and < 93f,
                "Tree travel should reveal a different side of the same level.");
            Require(Vector3.Angle(view.Up, initialUp) < .1f, "Trunk orbit should retain the inherited roll.");
            RunSmoothly(game, view, Vector2.right, 166);
            Require(Vector3.Angle(view.Forward, initialForward) < 1.5f, "The full tree orbit should close smoothly.");
            RunSmoothly(game, view, Vector2.right, 42);
            Vector3 exitForward = view.Forward;
            Vector3 exitPosition = game.transform.position;
            Require(game.SwitchBody(), "Human should fit beside the trunk.");
            Require(Vector3.Angle(view.Forward, exitForward) < .1f
                && Vector3.Distance(game.transform.position, exitPosition) < .0001f,
                "Switching out of the trunk orbit must keep the bearing and position.");
        }

        private static void PutHumanAt(PrototypeGame game, HumanController human, Vector3 position)
        {
            Require(!game.IsSnake, "Set up the next check in human form.");
            human.SetActiveBody(false);
            game.transform.position = position;
            human.SetActiveBody(true);
            Physics.SyncTransforms();
        }

        private static void RunTicks(PrototypeGame game, Vector2 input, int ticks)
        {
            for (int index = 0; index < ticks; ++index)
                game.Tick(input, false, Step);
        }

        private static void JumpToX(PrototypeGame game, EmbodiedCamera view, HumanController human,
            float destination, float platformTop)
        {
            Require(human.Grounded, $"Expected a grounded jump towards x={destination:F2}.");
            WalkToX(game, view, destination, true);
            RunTicks(game, Vector2.zero, 75);
            Require(human.Grounded && Mathf.Abs(game.transform.position.y - human.HalfHeight - platformTop) < .16f,
                $"Expected to land at x={destination:F2} on a platform at y={platformTop:F2}; player is at {game.transform.position}.");
        }

        private static void WalkToX(PrototypeGame game, EmbodiedCamera view, float destination, bool jump = false)
        {
            for (int tick = 0; tick < 240; ++tick)
            {
                float remaining = destination - game.transform.position.x;
                if (Mathf.Abs(remaining) < .055f)
                    return;
                float input = Mathf.Sign(remaining * view.Right.x);
                game.Tick(new Vector2(input, 0f), jump && tick == 0, Step);
            }
            throw new InvalidOperationException($"Could not reach x={destination:F2}; player is at {game.transform.position}.");
        }

        private static void RunSmoothly(PrototypeGame game, EmbodiedCamera view, Vector2 input, int ticks)
        {
            for (int index = 0; index < ticks; ++index)
            {
                Vector3 right = view.Right;
                game.Tick(input, false, Step);
                Require(Vector3.Angle(view.Right, right) < 5f, "Camera jumped during surface travel.");
            }
            Vector3 stoppedRight = view.Right;
            RunTicks(game, Vector2.zero, 12);
            Require(Vector3.Angle(view.Right, stoppedRight) < .1f, "Camera should stop rotating when the snake stops.");
        }

        private static void Require(bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException(description);
        }
    }
}
