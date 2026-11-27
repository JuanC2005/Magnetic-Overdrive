using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class GeneradorAvatarJoule
{
    [MenuItem("Herramientas/Crear Avatar Humanoid para Joule")]
    public static void CrearAvatar()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Detén el modo Play antes de generar el Avatar.");
            return;
        }

        GameObject seleccionado = Selection.activeGameObject;

        if (seleccionado == null)
        {
            Debug.LogError("Primero selecciona el modelo hijo Ankit en la Jerarquía.");
            return;
        }

        var mapaHuesos = new Dictionary<string, string>
        {
            { "Hips", "Hips" },
            { "Spine", "Spine" },
            { "Chest", "Spine1" },
            { "UpperChest", "Spine2" },
            { "Neck", "Neck" },
            { "Head", "Head" },
            { "LeftEye", "LeftEye" },
            { "RightEye", "RightEye" },

            { "LeftShoulder", "LeftShoulder" },
            { "LeftUpperArm", "LeftArm" },
            { "LeftLowerArm", "LeftForeArm" },
            { "LeftHand", "LeftHand" },

            { "RightShoulder", "RightShoulder" },
            { "RightUpperArm", "RightArm" },
            { "RightLowerArm", "RightForeArm" },
            { "RightHand", "RightHand" },

            { "LeftUpperLeg", "LeftUpLeg" },
            { "LeftLowerLeg", "LeftLeg" },
            { "LeftFoot", "LeftFoot" },
            { "LeftToes", "LeftToeBase" },

            { "RightUpperLeg", "RightUpLeg" },
            { "RightLowerLeg", "RightLeg" },
            { "RightFoot", "RightFoot" },
            { "RightToes", "RightToeBase" },

            // Dedos mano izquierda
            { "Left Thumb Proximal", "LeftHandThumb1" },
            { "Left Thumb Intermediate", "LeftHandThumb2" },
            { "Left Thumb Distal", "LeftHandThumb3" },
            { "Left Index Proximal", "LeftHandIndex1" },
            { "Left Index Intermediate", "LeftHandIndex2" },
            { "Left Index Distal", "LeftHandIndex3" },
            { "Left Middle Proximal", "LeftHandMiddle1" },
            { "Left Middle Intermediate", "LeftHandMiddle2" },
            { "Left Middle Distal", "LeftHandMiddle3" },
            { "Left Ring Proximal", "LeftHandRing1" },
            { "Left Ring Intermediate", "LeftHandRing2" },
            { "Left Ring Distal", "LeftHandRing3" },
            { "Left Little Proximal", "LeftHandPinky1" },
            { "Left Little Intermediate", "LeftHandPinky2" },
            { "Left Little Distal", "LeftHandPinky3" },

            // Dedos mano derecha
            { "Right Thumb Proximal", "RightHandThumb1" },
            { "Right Thumb Intermediate", "RightHandThumb2" },
            { "Right Thumb Distal", "RightHandThumb3" },
            { "Right Index Proximal", "RightHandIndex1" },
            { "Right Index Intermediate", "RightHandIndex2" },
            { "Right Index Distal", "RightHandIndex3" },
            { "Right Middle Proximal", "RightHandMiddle1" },
            { "Right Middle Intermediate", "RightHandMiddle2" },
            { "Right Middle Distal", "RightHandMiddle3" },
            { "Right Ring Proximal", "RightHandRing1" },
            { "Right Ring Intermediate", "RightHandRing2" },
            { "Right Ring Distal", "RightHandRing3" },
            { "Right Little Proximal", "RightHandPinky1" },
            { "Right Little Intermediate", "RightHandPinky2" },
            { "Right Little Distal", "RightHandPinky3" }
        };

        // Huesos que pasan de A-Pose a T-Pose horizontal al poner su localRotation en identity
        var huesosBrazosTPose = new HashSet<string>
        {
            "LeftArm", "LeftForeArm", "LeftHand",
            "RightArm", "RightForeArm", "RightHand"
        };

        Transform[] todosLosTransforms = seleccionado.GetComponentsInChildren<Transform>(true);
        Quaternion rotOriginalRaiz = seleccionado.transform.rotation;
        var rotacionesOriginales = new Dictionary<Transform, Quaternion>();

        Avatar avatar = null;

        try
        {
            // 1. Alinear raíz y estirar brazos en T-Pose exacta
            seleccionado.transform.rotation = Quaternion.identity;

            foreach (Transform t in todosLosTransforms)
            {
                if (huesosBrazosTPose.Contains(t.name))
                {
                    rotacionesOriginales[t] = t.localRotation;
                    t.localRotation = Quaternion.identity;
                }
            }

            // 2. Registrar esqueleto ya en T-Pose
            var nombresExistentes = new HashSet<string>();
            var listaEsqueleto = new List<SkeletonBone>();

            foreach (Transform t in todosLosTransforms)
            {
                nombresExistentes.Add(t.name);
                listaEsqueleto.Add(new SkeletonBone
                {
                    name = t.name,
                    position = t == seleccionado.transform ? Vector3.zero : t.localPosition,
                    rotation = t == seleccionado.transform ? Quaternion.identity : t.localRotation,
                    scale = t == seleccionado.transform ? Vector3.one : t.localScale
                });
            }

            var listaHumanBones = new List<HumanBone>();
            foreach (var par in mapaHuesos)
            {
                if (nombresExistentes.Contains(par.Value))
                {
                    HumanBone hb = new HumanBone
                    {
                        humanName = par.Key,
                        boneName = par.Value
                    };
                    hb.limit.useDefaultValues = true;
                    listaHumanBones.Add(hb);
                }
            }

            HumanDescription descripcion = new HumanDescription
            {
                human = listaHumanBones.ToArray(),
                skeleton = listaEsqueleto.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            avatar = AvatarBuilder.BuildHumanAvatar(seleccionado, descripcion);
            avatar.name = "JouleHumanoidAvatar";
        }
        finally
        {
            // 3. Restaurar las rotaciones originales del modelo en escena
            foreach (var par in rotacionesOriginales)
            {
                par.Key.localRotation = par.Value;
            }
            seleccionado.transform.rotation = rotOriginalRaiz;
        }

        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            Debug.LogError("No se pudo construir el Avatar Humanoid. Verifica que seleccionaste a Ankit en la Jerarquía.");
            return;
        }

        string ruta = AssetDatabase.IsValidFolder("Assets/Models/Joule")
            ? "Assets/Models/Joule/JouleHumanoidAvatar.asset"
            : "Assets/JouleHumanoidAvatar.asset";

        // Eliminar el asset anterior para evitar referencias en caché con la A-Pose vieja
        if (AssetDatabase.LoadAssetAtPath<Avatar>(ruta) != null)
        {
            AssetDatabase.DeleteAsset(ruta);
        }

        AssetDatabase.CreateAsset(avatar, ruta);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Animator anim = seleccionado.GetComponent<Animator>();
        if (anim == null)
        {
            anim = seleccionado.AddComponent<Animator>();
        }
        anim.avatar = avatar;
        anim.applyRootMotion = false;
        EditorUtility.SetDirty(anim);

        Debug.Log("¡Listo! Avatar Humanoid regenerado en T-Pose en: " + ruta);
    }
}