using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace IdleIdle.EditorTools
{
    /// <summary>
    /// Gera o Animator Controller padrão dos personagens com ossos (2D Animation) ou modelo 3D:
    /// os parâmetros que o <c>CharacterView</c> aciona, os estados e as transições entre eles, com
    /// clipes vazios no lugar das animações. Cada personagem usa um Animator Override Controller em
    /// cima deste, trocando só os clipes. Fluxo em <c>docs/fluxos/boneco-com-ossos.md</c>.
    /// </summary>
    public static class CharacterAnimatorBuilder
    {
        /// <summary>Pasta onde ficam o controller e os clipes vazios.</summary>
        public const string AnimationFolder = "Assets/_Project/Art/Animation";

        /// <summary>Caminho do controller padrão.</summary>
        public const string ControllerPath = AnimationFolder + "/CharacterBase.controller";

        // Nomes iguais aos de CharacterView (Animator.StringToHash usa o nome).
        private const string RunningParameter = "Running";
        private const string AttackParameter = "Attack";
        private const string HitParameter = "Hit";
        private const string DieParameter = "Die";
        private const string RespawnParameter = "Respawn";

        // Mistura curta entre animações, em segundos: rápida para o golpe parecer imediato.
        private const float BlendSeconds = 0.08f;

        /// <summary>Cria (ou recria) o controller padrão e os clipes vazios.</summary>
        [MenuItem("IdleIdle/Arte/Criar Animator padrão de personagem")]
        public static void CreateBaseController()
        {
            Directory.CreateDirectory(AnimationFolder);
            AssetDatabase.DeleteAsset(ControllerPath); // recria do zero para refletir mudanças aqui

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(RunningParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AttackParameter, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(HitParameter, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(DieParameter, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(RespawnParameter, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = AddState(machine, "Idle", loop: true, new Vector3(300f, 0f));
            AnimatorState run = AddState(machine, "Run", loop: true, new Vector3(300f, 120f));
            AnimatorState attack = AddState(machine, "Attack", loop: false, new Vector3(600f, -120f));
            AnimatorState hit = AddState(machine, "Hit", loop: false, new Vector3(600f, 0f));
            AnimatorState die = AddState(machine, "Die", loop: false, new Vector3(600f, 120f));
            AnimatorState respawn = AddState(machine, "Respawn", loop: false, new Vector3(600f, 240f));
            machine.defaultState = idle;

            // Parado ↔ andando pelo bool, sem esperar o clipe acabar.
            AddBoolTransition(idle, run, RunningParameter, true);
            AddBoolTransition(run, idle, RunningParameter, false);

            // Ataque, golpe e volta: de qualquer estado, e voltam ao parado ao fim do clipe.
            AddTriggerFromAny(machine, attack, AttackParameter);
            AddTriggerFromAny(machine, hit, HitParameter);
            AddTriggerFromAny(machine, respawn, RespawnParameter);
            AddReturnWhenFinished(attack, idle);
            AddReturnWhenFinished(hit, idle);
            AddReturnWhenFinished(respawn, idle);

            // Morte: fica no último quadro até o boneco voltar ao pool (o Respawn o tira dali).
            AddTriggerFromAny(machine, die, DieParameter);

            AssetDatabase.SaveAssets();
            Debug.Log("IdleIdle: Animator padrão criado em " + ControllerPath);
        }

        // Estado com um clipe vazio de mesmo nome, que o Override Controller troca pelo de verdade.
        private static AnimatorState AddState(AnimatorStateMachine machine, string name, bool loop, Vector3 position)
        {
            string clipPath = AnimationFolder + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AnimatorState state = machine.AddState(name, position);
            state.motion = clip;
            return state;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = BlendSeconds;
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
        }

        private static void AddTriggerFromAny(AnimatorStateMachine machine, AnimatorState to, string trigger)
        {
            AnimatorStateTransition transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.duration = BlendSeconds;
            transition.canTransitionToSelf = true; // ataques seguidos recomeçam o clipe
            transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        private static void AddReturnWhenFinished(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = true;
            transition.exitTime = 1f;
            transition.duration = BlendSeconds;
        }
    }
}
