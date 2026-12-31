using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private static Mesh token, carbine, twin, pipeWeapon, fuelPump, charger, rescue;
        internal static Mesh RewardWeapon(WeaponSettings.WeaponModel model) =>
            model == WeaponSettings.WeaponModel.Rifle ? (carbine ??= CreateLongGun(false, true))
                : (twin ??= CreateWeapon(true, true));

        internal static Mesh Experience
        {
            get
            {
                if (token != null) return token;
                var m = new ModelBuilder();
                m.Profile(Vector3.zero, Paint.Cyan, 1, 6, (-.19f,.02f,.02f,0), (0,.15f,.15f,0), (.2f,.02f,.02f,0));
                m.Profile(Vector3.zero, Paint.Ivory, 1, 6, (-.016f,.154f,.154f,0), (.016f,.154f,.154f,0));
                return token = m.Build("Experience");
            }
        }

        internal static Mesh PipeWeapon
        {
            get
            {
                if (pipeWeapon != null) return pipeWeapon;
                var m = new ModelBuilder();
                m.Barrel(.052f, -.085f, -.19f, 1.04f, .046f, Paint.Silver);
                m.Barrel(.052f, -.085f, -.11f, .24f, .052f, Paint.Ink);
                m.Barrel(.052f, -.085f, .87f, .99f, .062f, Paint.Rust);
                return pipeWeapon = m.Build("Steel pipe");
            }
        }

        internal static Mesh ServicePoint(bool electric)
        {
            if (electric ? charger != null : fuelPump != null) return electric ? charger : fuelPump;
            var m = new ModelBuilder();
            Paint stripe = electric ? Paint.Cyan : Paint.Amber;
            m.RoundedBox(0,.1f,0,.88f,.2f,.68f,Paint.Steel,.06f);
            m.RoundedBox(0,.89f,0,.71f,1.53f,.48f,Paint.Ivory,.09f);
            m.RoundedBox(0,.54f,0,.725f,.67f,.50f,stripe,.035f);
            m.RoundedBox(0,1.68f,0,.81f,.19f,.6f,stripe,.05f);
            m.RoundedBox(0,1.22f,.23f,.56f,.46f,.065f,Paint.Ink,.028f);
            for (int i = 0; i < 4; i++)
                m.RoundedBox(-.15f + .1f*i,1.23f,.265f,.065f,.14f,.016f,stripe,.006f);
            m.Pipe(new Vector3(.33f,1.5f,0), new Vector3(.46f,.34f,.1f), .032f,Paint.Boots);
            m.Pipe(new Vector3(.46f,.34f,.1f),new Vector3(.29f,.92f,.28f),.031f,Paint.Boots);
            m.RoundedBox(.28f,.94f,.29f,.105f,.23f,.1f,Paint.Steel,.025f);
            var mesh = m.Build(electric ? "Charging station" : "Petrol station");
            if (electric) charger = mesh;
            else fuelPump = mesh;
            return mesh;
        }

        internal static Mesh Helicopter
        {
            get
            {
                if (rescue != null) return rescue;
                var m = new ModelBuilder();
                m.Profile(Vector3.zero,Paint.Ivory,1,20,(.44f,.64f,1.38f,0),(.8f,1.03f,2.03f,0),
                    (1.38f,1.06f,2.15f,.12f),(2.18f,.82f,1.52f,0),(2.43f,.48f,.96f,-.22f));
                m.Profile(new Vector3(0,0,1.04f),Paint.Navy,1,16,(1.23f,.94f,1.27f,0),
                    (1.54f,.95f,1.17f,0),(2.13f,.74f,.82f,-.17f));
                m.Pipe(new Vector3(0,1.3f,-1),new Vector3(0,1.94f,-5.65f),.24f,Paint.Amber);
                m.Pipe(new Vector3(0,1.92f,-5.5f),new Vector3(0,3.07f,-5.94f),.18f,Paint.Rust);
                m.Pipe(Vector3.up*2.28f, Vector3.up*2.85f,.12f,Paint.Steel);
                m.RoundedBox(0,2.84f,0,8.4f,.08f,.22f,Paint.Boots,.03f);
                m.RoundedBox(0,2.88f,0,.22f,.08f,8.4f,Paint.Boots,.03f);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.RoundedBox(s*.994f,1.35f,-.24f,.16f,1.28f,1.24f,Paint.Amber,.07f);
                    m.RoundedBox(s*1.08f,1.61f,-.24f,.04f,.54f,.96f,Paint.Navy,.018f);
                    m.Pipe(new Vector3(s*.97f,.07f,-1.8f),new Vector3(s*.97f,.07f,1.8f),.073f,Paint.Steel);
                    for (int z = -1; z <= 1; z += 2)
                        m.Pipe(new Vector3(s*.97f,.07f,z),new Vector3(s*.58f,.74f,z),.065f,Paint.Steel);
                }
                return rescue = m.Build("Rescue helicopter");
            }
        }
    }
}
