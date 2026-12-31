using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private static readonly System.Collections.Generic.Dictionary<(WeaponSettings.WeaponModel, bool, GunPart), Mesh> modifiedGuns = new();

        internal static Mesh ModifiedGun(WeaponSettings.WeaponModel kind, bool special, GunPart part)
        {
            var key = (kind, special, part);
            if (modifiedGuns.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            return modifiedGuns[key] = kind switch
            {
                WeaponSettings.WeaponModel.Smg => CreateLongGun(true, false, part),
                WeaponSettings.WeaponModel.Rifle => CreateLongGun(false, special, part),
                WeaponSettings.WeaponModel.Shotgun => CreateWeapon(true, special, part),
                _ => CreateWeapon(false, false, part)
            };
        }

        private static void AddPart(ModelBuilder model, GunPart part, float height, float muzzle, float magY, float magZ, bool twin = false)
        {
            if (part == GunPart.Suppressor)
            {
                for (int i = twin ? -1 : 0; i <= (twin ? 1 : 0); i += 2)
                {
                    float x = i * .047f, r = twin ? .046f : .059f;
                    model.Barrel(x, height, muzzle - .014f, muzzle + .16f, r, Paint.Ink);
                    model.Barrel(x, height, muzzle + .018f, muzzle + .042f, r + .004f, Paint.Silver);
                    model.Barrel(x, height, muzzle + .127f, muzzle + .145f, r + .004f, Paint.Steel);
                }
            }
            else if (part == GunPart.Sight)
            {
                model.RoundedBox(0,.143f,.149f,.068f,.09f,.125f,Paint.Navy,.012f);
                model.Barrel(0,.212f,.044f,.275f,.052f,Paint.Boots,Paint.Cyan);
                model.Barrel(0,.212f,.052f,.072f,.057f,Paint.Silver,Paint.Cyan);
                model.Barrel(0,.212f,.24f,.29f,.059f,Paint.Steel,Paint.Cyan);
            }
            else if (part == GunPart.Magazine)
            {
                model.RoundedBox(0,magY,magZ,.092f,.115f,.118f,Paint.Steel,.014f);
                model.RoundedBox(0,magY-.052f,magZ,.103f,.03f,.13f,Paint.Amber,.009f);
            }
        }

        private static Mesh CreateWeapon(bool shotgun, bool twin = false, GunPart part = GunPart.None)
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, -.076f, -.004f, .096f, .205f, .136f, Paint.Boots, .024f);
            if (shotgun)
            {
                model.RoundedBox(0, -.020f, -.162f, .118f, .148f, .326f, Paint.Rust, .050f);
                model.RoundedBox(0, -.022f, -.328f, .118f, .162f, .036f, Paint.Boots, .012f);
                model.RoundedBox(0, .038f, .136f, .144f, .134f, .296f, Paint.Steel, .026f);
                if (twin)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * .047f;
                        model.Barrel(x, .084f, .225f, .735f, .042f, Paint.Silver);
                        model.Barrel(x, .084f, .635f, .703f, .046f, Paint.Boots);
                        model.Pipe(new Vector3(0,.018f,.237f), new Vector3(side * .087f,.018f,.237f), .027f, Paint.Amber);
                        model.RoundedBox(side * .071f, .066f, .108f, .014f, .045f, .184f, Paint.Amber, .006f);
                    }
                    model.Box(0,.115f,.144f,.027f,.029f,.116f,Paint.Boots,.006f);
                }
                else model.Barrel(0, .084f, .225f, .735f, .048f, Paint.Steel);
                model.Box(0, .134f, .472f, .036f, .010f, .430f, Paint.Silver, .003f);
                model.RoundedBox(0, -.004f, .405f, .164f, .114f, .265f, Paint.Rust, .038f);
                for (int i = 0; i < 4; i++)
                    model.Box(0, -.004f, .326f + i * .049f, .168f, .082f, .011f, Paint.Boots, .004f);
                model.Box(0, .136f, .675f, .026f, .026f, .028f, Paint.Amber, .006f);
                AddReceiverDetail(model, .073f, .048f, .146f);
            }
            else
            {
                model.RoundedBox(0, .018f, .118f, .122f, .088f, .368f, Paint.Steel, .020f);
                model.RoundedBox(0, .086f, .124f, .116f, .088f, .432f, Paint.Silver, .024f);
                model.Barrel(0, .086f, .312f, .382f, .038f, Paint.Steel);
                model.Box(0, .136f, .302f, .026f, .024f, .032f, Paint.Amber, .005f);
                model.Box(0, .135f, -.068f, .064f, .024f, .036f, Paint.Boots, .006f);
                for (int i = 0; i < 4; i++)
                    model.Box(0, .084f, -.052f + i * .029f, .120f, .046f, .008f, Paint.Steel, .003f,
                        new Vector3(13f, 0, 0));
                model.Box(0, -.092f, .112f, .088f, .024f, .126f, Paint.Boots, .007f);
                model.Box(0, -.046f, .172f, .086f, .094f, .026f, Paint.Boots, .007f,
                    new Vector3(-13f, 0, 0));
                AddReceiverDetail(model, .059f, .092f, .110f);
            }
            AddPart(model, part, shotgun ? .084f : .086f, shotgun ? .735f : .382f, -.217f, -.004f, twin);
            return model.Build(shotgun ? "Shotgun" : "Pistol");
        }

        private static Mesh CreateClub()
        {
            var model = new ModelBuilder();
            model.RoundedBox(.052f, -.085f, .20f, .084f, .088f, .54f, Paint.Rust, .028f);
            model.RoundedBox(.052f, -.085f, .52f, .142f, .144f, .38f, Paint.OchreSkin, .048f);
            model.RoundedBox(.052f, -.085f, -.012f, .094f, .098f, .165f, Paint.Boots, .028f);
            for (int i = 0; i < 4; i++)
                model.RoundedBox(.052f, -.085f, -.065f + i * .039f, .098f, .102f, .010f, Paint.Denim, .004f);
            model.Box(.088f, -.020f, .53f, .011f, .006f, .19f, Paint.Rust, .002f, new Vector3(0f, 8f, 0f));
            model.Box(.040f, -.008f, .50f, .008f, .004f, .23f, Paint.Rust, .002f, new Vector3(0f, -4f, 0f));
            return model.Build("Club");
        }

        private static Mesh CreateFistIcon()
        {
            var model = new ModelBuilder();
            // Stylized clenched fist silhouette for the weapon switcher preview.
            model.RoundedBox(0f, 0f, .04f, .15f, .14f, .17f, Paint.TravelerSkin, .042f);
            for (int i = 0; i < 4; i++)
                model.RoundedBox(-.051f + i * .034f, .025f, .115f, .031f, .078f, .048f, Paint.Peach, .012f);
            model.RoundedBox(-.068f, -.018f, .095f, .042f, .052f, .095f, Paint.TravelerSkin, .016f);
            model.RoundedBox(0f, -.02f, -.095f, .115f, .11f, .13f, Paint.Jacket, .026f);
            return model.Build("Fists");
        }

        // The support hand and the cartridge are separate from the fixed firing grip.
        private static Mesh reloadPalm, spareMagazine, spareShell;
        internal static Mesh ReloadPalm()
        {
            if (reloadPalm) return reloadPalm;
            var model = new ModelBuilder();
            model.Limb(new Vector3(-.19f, -.34f, -.22f), Vector3.zero, .123f, Paint.Jacket);
            model.Limb(new Vector3(-.044f, -.08f, -.05f), Vector3.zero, .131f, Paint.DeepGreen);
            model.RoundedBox(0, .023f, .015f, .107f, .12f, .139f, Paint.TravelerSkin, .035f);
            for (int i = 0; i < 4; i++)
                model.RoundedBox(.039f, -.013f + i * .024f, .072f, .090f, .023f, .046f, Paint.Peach, .011f);
            model.RoundedBox(.049f, .058f, -.021f, .067f, .038f, .092f, Paint.TravelerSkin, .018f);
            return reloadPalm = model.Build("Loading hand");
        }

        internal static Mesh ReloadAmmo(bool shell)
        {
            if (shell && spareShell) return spareShell;
            if (!shell && spareMagazine) return spareMagazine;
            var model = new ModelBuilder();
            if (shell)
            {
                model.Barrel(0, 0, -.048f, .046f, .019f, Paint.Rust);
                model.Barrel(0, 0, -.052f, -.029f, .020f, Paint.Amber);
                return spareShell = model.Build("Shotgun shell");
            }
            model.RoundedBox(0, 0, 0, .049f, .14f, .072f, Paint.Steel, .009f);
            model.RoundedBox(0, -.068f, 0, .059f, .018f, .078f, Paint.Ink, .005f);
            model.Barrel(0, .070f, -.028f, .030f, .012f, Paint.Amber);
            return spareMagazine = model.Build("Spare magazine");
        }

        private static Mesh CreateLongGun(bool compact, bool carbine = false, GunPart part = GunPart.None)
        {
            var model = new ModelBuilder();
            float muzzle = compact ? .58f : carbine ? .74f : .88f;
            model.RoundedBox(0, -.066f, .010f, .094f, .188f, .106f, Paint.Boots, .022f);
            model.RoundedBox(0, .038f, .192f, compact ? .142f : .118f, .118f, .472f, Paint.Steel, .024f);
            model.RoundedBox(0, .078f, .184f, .116f, .058f, .448f, Paint.Silver, .020f);
            model.Barrel(0, .078f, muzzle - .38f, muzzle - .040f, .034f, Paint.Silver);
            model.Barrel(0, .078f, muzzle - .066f, muzzle, .045f, Paint.Steel);
            model.Box(0, -.102f, compact ? .246f : .172f, .084f, compact ? .238f : .186f,
                compact ? .082f : .128f, Paint.Ink, .014f, new Vector3(compact ? -5f : -16f, 0, 0));
            float stock = compact ? -.158f : -.212f;
            model.RoundedBox(0, .036f, stock, .098f, compact ? .084f : .112f, compact ? .242f : .332f,
                compact ? Paint.Navy : Paint.Rust, .036f);
            model.RoundedBox(0, .016f, stock * 1.72f, .096f, .118f, .038f, Paint.Boots, .010f);
            model.RoundedBox(0, .036f, compact ? .374f : .448f, compact ? .146f : .122f, .104f,
                compact ? .152f : .246f, compact ? Paint.Navy : Paint.Rust, .018f);
            for (int i = 0; i < 3; i++)
                model.Box(0, .050f, (compact ? .326f : .388f) + i * .050f,
                    compact ? .149f : .126f, .024f, .014f, Paint.Ink, .004f);
            if (compact)
            {
                model.RoundedBox(0, .122f, .094f, .068f, .036f, .068f, Paint.Boots, .014f);
                model.Box(0, .124f, .420f, .038f, .048f, .044f, Paint.Steel, .008f);
            }
            else if (carbine)
            {
                model.Box(0,.119f,.18f,.088f,.028f,.117f,Paint.Ink,.007f);
                model.Barrel(0,.166f,.122f,.230f,.049f,Paint.Amber,Paint.Cyan);
                for (int side = -1; side <= 1; side += 2)
                {
                    model.Box(side*.065f,.034f,.367f,.018f,.056f,.115f,Paint.Amber,.007f);
                    model.Pipe(new Vector3(side*.033f,.02f,-.24f),new Vector3(side*.033f,.02f,-.02f),.014f,Paint.Steel);
                }
            }
            else
            {
                model.Box(0, .116f, .204f, .076f, .048f, .154f, Paint.Steel, .010f);
                model.Barrel(0, .164f, .072f, .312f, .036f, Paint.Boots);
                model.Barrel(0, .164f, .268f, .326f, .046f, Paint.Steel, Paint.Cyan);
                model.Box(0, .204f, .196f, .034f, .022f, .028f, Paint.Silver, .006f);
            }
            AddReceiverDetail(model, compact ? .072f : .060f, .052f, .246f);
            for (int i = 0; i < 4; i++)
                model.Box(0, .108f, .272f + i * .027f, .066f, .012f, .010f, Paint.Steel, .003f);
            AddPart(model, part, .078f, muzzle, compact ? -.253f : -.228f, compact ? .257f : .196f);
            return model.Build(compact ? "SMG" : "Rifle");
        }
    }
}
