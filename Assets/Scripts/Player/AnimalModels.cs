using DungeonSkills.Visual;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>
    /// Low-poly animal bodies split into animatable parts (body, head, two legs, two arms or
    /// wings). Every animal uses the same rig layout, so walking, attacking and dodging
    /// animations work for all of them.
    /// </summary>
    public static class AnimalModels
    {
        public class Model
        {
            public Mesh Body, Head, Leg, ArmL, ArmR;
            public Vector3 HeadPivot, LegPivot, ArmPivot, HandOffset;
            public bool ShowWeapon = true;
        }

        public static Model Build(string id)
        {
            switch (id)
            {
                case "turtle": return Turtle();
                case "pelican": return Pelican();
                case "chicken": return Chicken();
                default: return Rabbit();
            }
        }

        static Model Rabbit()
        {
            var m = new Model
            {
                LegPivot = new Vector3(0.15f, 0.32f, -0.02f),
                ArmPivot = new Vector3(0.25f, 0.72f, 0.08f),
                HeadPivot = new Vector3(0f, 0.86f, 0.02f),
                HandOffset = new Vector3(0f, -0.25f, 0.02f)
            };
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.58f, 0f), new Vector3(0.3f, 0.32f, 0.28f), PaletteColor.FurBrown, 301, 0.1f);
            b.Blob(new Vector3(0f, 0.55f, 0.13f), new Vector3(0.19f, 0.22f, 0.15f), PaletteColor.FurLight, 302, 0.08f);
            b.Blob(new Vector3(0f, 0.45f, -0.28f), Vector3.one * 0.11f, PaletteColor.FurLight, 303, 0.1f);
            m.Body = b.ToMesh("RabbitBody");

            b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.17f, 0.04f), new Vector3(0.23f, 0.2f, 0.21f), PaletteColor.FurBrown, 304, 0.08f);
            b.Blob(new Vector3(0f, 0.11f, 0.2f), new Vector3(0.11f, 0.07f, 0.07f), PaletteColor.FurLight, 305, 0.08f);
            b.Box(new Vector3(0f, 0.15f, 0.265f), new Vector3(0.05f, 0.04f, 0.03f), PaletteColor.Pink);
            b.Box(new Vector3(-0.1f, 0.21f, 0.2f), new Vector3(0.05f, 0.07f, 0.03f), PaletteColor.Black);
            b.Box(new Vector3(0.1f, 0.21f, 0.2f), new Vector3(0.05f, 0.07f, 0.03f), PaletteColor.Black);
            foreach (float side in new[] { -1f, 1f })
            {
                b.SetTransform(new Vector3(side * 0.09f, 0.48f, -0.02f), Quaternion.Euler(-8f, 0f, -side * 10f));
                b.Box(Vector3.zero, new Vector3(0.09f, 0.42f, 0.05f), PaletteColor.FurBrown);
                b.Box(new Vector3(0f, 0.02f, 0.027f), new Vector3(0.045f, 0.3f, 0.01f), PaletteColor.Pink);
            }
            b.ResetTransform();
            m.Head = b.ToMesh("RabbitHead");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.16f, 0.22f, 0.2f), PaletteColor.FurBrown);
            b.Box(new Vector3(0f, -0.28f, 0.08f), new Vector3(0.14f, 0.08f, 0.34f), PaletteColor.FurLight);
            m.Leg = b.ToMesh("RabbitLeg");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.12f, 0f), new Vector3(0.09f, 0.24f, 0.09f), PaletteColor.FurLight);
            m.ArmL = m.ArmR = b.ToMesh("RabbitArm");
            return m;
        }

        static Model Turtle()
        {
            var m = new Model
            {
                LegPivot = new Vector3(0.25f, 0.28f, -0.22f),
                ArmPivot = new Vector3(0.34f, 0.44f, 0.2f),
                HeadPivot = new Vector3(0f, 0.44f, 0.5f),
                HandOffset = new Vector3(0f, -0.3f, 0.03f)
            };
            var b = new MeshBuilder();
            b.Prism(new Vector3(0f, 0.2f, 0f), 0.48f, 0.54f, 0.13f, 8, PaletteColor.Cream, PaletteColor.Cream, 0f, true);
            b.Prism(new Vector3(0f, 0.3f, 0f), 0.6f, 0.58f, 0.06f, 8, PaletteColor.Moss, null, 22.5f);
            b.Prism(new Vector3(0f, 0.36f, 0f), 0.57f, 0.32f, 0.36f, 8, PaletteColor.ShellGreen, PaletteColor.ShellGreen, 22.5f);
            b.Blob(new Vector3(0f, 0.7f, 0f), new Vector3(0.33f, 0.12f, 0.33f), PaletteColor.ShellGreen, 311, 0.08f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                b.Blob(new Vector3(Mathf.Cos(a) * 0.36f, 0.58f, Mathf.Sin(a) * 0.36f), new Vector3(0.12f, 0.05f, 0.12f), PaletteColor.Moss, 312 + i, 0.1f);
            }
            b.SetTransform(new Vector3(0f, 0.32f, -0.55f), Quaternion.Euler(-100f, 0f, 0f));
            b.Prism(Vector3.zero, 0.07f, 0f, 0.18f, 4, PaletteColor.TurtleSkin);
            b.ResetTransform();
            m.Body = b.ToMesh("TurtleBody");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.17f, 0.22f), PaletteColor.TurtleSkin);
            b.Blob(new Vector3(0f, 0.1f, 0.18f), new Vector3(0.17f, 0.15f, 0.2f), PaletteColor.TurtleSkin, 320, 0.06f);
            b.Box(new Vector3(-0.09f, 0.15f, 0.29f), new Vector3(0.05f, 0.06f, 0.03f), PaletteColor.Black);
            b.Box(new Vector3(0.09f, 0.15f, 0.29f), new Vector3(0.05f, 0.06f, 0.03f), PaletteColor.Black);
            b.Box(new Vector3(0f, 0.05f, 0.36f), new Vector3(0.1f, 0.02f, 0.02f), PaletteColor.ShellDark);
            m.Head = b.ToMesh("TurtleHead");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.14f, 0f), new Vector3(0.17f, 0.28f, 0.19f), PaletteColor.TurtleSkin);
            m.Leg = b.ToMesh("TurtleLeg");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.15f, 0.02f), new Vector3(0.14f, 0.3f, 0.18f), PaletteColor.TurtleSkin);
            m.ArmL = m.ArmR = b.ToMesh("TurtleFlipper");
            return m;
        }

        static Model Pelican()
        {
            var m = new Model
            {
                LegPivot = new Vector3(0.12f, 0.5f, 0f),
                ArmPivot = new Vector3(0.3f, 0.95f, -0.02f),
                HeadPivot = new Vector3(0f, 1.05f, 0.18f),
                HandOffset = new Vector3(0f, -0.38f, 0.05f)
            };
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.8f, -0.05f), new Vector3(0.3f, 0.33f, 0.38f), PaletteColor.Feather, 330, 0.08f);
            b.SetTransform(new Vector3(0f, 0.7f, -0.42f), Quaternion.Euler(-120f, 0f, 0f));
            b.Prism(Vector3.zero, 0.14f, 0.02f, 0.28f, 4, PaletteColor.FeatherGrey, null, 45f);
            b.ResetTransform();
            m.Body = b.ToMesh("PelicanBody");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.12f, 0.3f, 0.12f), PaletteColor.Feather);
            b.Blob(new Vector3(0f, 0.33f, 0.04f), new Vector3(0.15f, 0.14f, 0.16f), PaletteColor.Feather, 331, 0.06f);
            b.Box(new Vector3(0f, 0.32f, 0.36f), new Vector3(0.09f, 0.05f, 0.44f), PaletteColor.Beak);
            b.Blob(new Vector3(0f, 0.22f, 0.32f), new Vector3(0.08f, 0.08f, 0.2f), PaletteColor.Ember, 332, 0.1f);
            b.Box(new Vector3(-0.09f, 0.37f, 0.12f), new Vector3(0.04f, 0.05f, 0.03f), PaletteColor.Black);
            b.Box(new Vector3(0.09f, 0.37f, 0.12f), new Vector3(0.04f, 0.05f, 0.03f), PaletteColor.Black);
            m.Head = b.ToMesh("PelicanHead");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.23f, 0f), new Vector3(0.06f, 0.46f, 0.06f), PaletteColor.Beak);
            b.Box(new Vector3(0f, -0.48f, 0.06f), new Vector3(0.18f, 0.04f, 0.2f), PaletteColor.Beak);
            m.Leg = b.ToMesh("PelicanLeg");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.18f, -0.05f), new Vector3(0.08f, 0.42f, 0.3f), PaletteColor.FeatherGrey);
            b.Box(new Vector3(0f, -0.38f, -0.1f), new Vector3(0.06f, 0.12f, 0.22f), PaletteColor.StoneDark);
            m.ArmL = m.ArmR = b.ToMesh("PelicanWing");
            return m;
        }

        static Model Chicken()
        {
            var m = new Model
            {
                LegPivot = new Vector3(0.1f, 0.3f, 0f),
                ArmPivot = new Vector3(0.3f, 0.64f, 0f),
                HeadPivot = new Vector3(0f, 0.78f, 0.18f),
                HandOffset = new Vector3(0f, -0.2f, 0.05f),
                ShowWeapon = false
            };
            var b = new MeshBuilder();
            b.Blob(new Vector3(0f, 0.55f, 0f), new Vector3(0.32f, 0.3f, 0.34f), PaletteColor.Feather, 340, 0.08f);
            for (int i = -1; i <= 1; i++)
            {
                b.SetTransform(new Vector3(i * 0.08f, 0.75f, -0.28f), Quaternion.Euler(-35f, 0f, i * 18f));
                b.Box(Vector3.zero, new Vector3(0.08f, 0.32f, 0.06f), PaletteColor.Feather);
            }
            b.ResetTransform();
            m.Body = b.ToMesh("ChickenBody");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, 0.15f, 0.02f), new Vector3(0.22f, 0.24f, 0.22f), PaletteColor.Feather);
            b.Box(new Vector3(0f, 0.33f, 0f), new Vector3(0.06f, 0.1f, 0.18f), PaletteColor.FlowerRed);
            b.Box(new Vector3(0f, 0.36f, 0.05f), new Vector3(0.05f, 0.08f, 0.06f), PaletteColor.FlowerRed);
            b.SetTransform(new Vector3(0f, 0.14f, 0.12f), Quaternion.Euler(90f, 0f, 0f));
            b.Prism(Vector3.zero, 0.065f, 0f, 0.15f, 4, PaletteColor.Beak, null, 45f);
            b.ResetTransform();
            b.Box(new Vector3(0f, 0.04f, 0.14f), new Vector3(0.05f, 0.08f, 0.04f), PaletteColor.FlowerRed);
            b.Box(new Vector3(-0.1f, 0.19f, 0.12f), new Vector3(0.03f, 0.05f, 0.03f), PaletteColor.Black);
            b.Box(new Vector3(0.1f, 0.19f, 0.12f), new Vector3(0.03f, 0.05f, 0.03f), PaletteColor.Black);
            m.Head = b.ToMesh("ChickenHead");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.14f, 0f), new Vector3(0.05f, 0.28f, 0.05f), PaletteColor.Beak);
            b.Box(new Vector3(0f, -0.29f, 0.05f), new Vector3(0.14f, 0.03f, 0.16f), PaletteColor.Beak);
            m.Leg = b.ToMesh("ChickenLeg");

            b = new MeshBuilder();
            b.Box(new Vector3(0f, -0.1f, -0.02f), new Vector3(0.07f, 0.26f, 0.26f), PaletteColor.Feather);
            m.ArmL = m.ArmR = b.ToMesh("ChickenWing");
            return m;
        }
    }
}
