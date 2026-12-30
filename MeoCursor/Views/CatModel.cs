using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MeoCursor;

internal sealed class CatModel
{
    private static readonly MeshGeometry3D Sphere = MakeSphere();
    private static readonly MeshGeometry3D PointedEar = MakeEar();
    private static readonly MeshGeometry3D SleekLimb = MakeLimb();
    private static readonly MeshGeometry3D Skull = MakeSphere(64, 32);

    private readonly AxisAngleRotation3D facing = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D bodyPitch = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D bodyRoll = new(new Vector3D(0, 0, 1), 0);
    private readonly ScaleTransform3D bodyStretch = new(1, 1, 1, 0, -.22, -.20);
    private readonly TranslateTransform3D bounce = new();

    private readonly AxisAngleRotation3D spineArch = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D spineSway = new(new Vector3D(0, 1, 0), 0);

    private readonly TranslateTransform3D headOffset = new();
    private readonly AxisAngleRotation3D headPitch = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D headTilt = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D headYaw = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D[] earTwitch = new AxisAngleRotation3D[2];

    private readonly AxisAngleRotation3D[] upperLeg = new AxisAngleRotation3D[4];
    private readonly AxisAngleRotation3D[] lowerLeg = new AxisAngleRotation3D[4];
    private readonly TranslateTransform3D[] legShift = new TranslateTransform3D[4];

    private readonly AxisAngleRotation3D tailYaw = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D tailPitch = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D tailRoll = new(new Vector3D(0, 0, 1), 0);
    private readonly GeometryModel3D head;
    private readonly Material openEyes;
    private readonly Lazy<Material> closedEyes;

    public CatModel(Viewport3D view, string style)
    {
        var coat = new CatCoat(style);
        bool white = style == "white";
        bool orange = style == "orange";

        view.Camera = new OrthographicCamera(new Point3D(0, 3.2, 9), new Vector3D(0, -3.2, -9),
            new Vector3D(0, 1, 0), 5.65);
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(156, 151, 161)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(165, 162, 151), new Vector3D(1, -2, -1)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(102, 111, 128), new Vector3D(-1, -1, 1)));
        view.Children.Add(new ModelVisual3D { Content = scene });

        var cat = new Model3DGroup { Transform = new RotateTransform3D(facing) };
        scene.Children.Add(cat);

        var body = new Model3DGroup
        {
            Transform = new Transform3DGroup
            {
                Children =
                {
                    bodyStretch,
                    new RotateTransform3D(bodyPitch, 0, -.24, .10),
                    new RotateTransform3D(bodyRoll, 0, -.24, -.20),
                    bounce
                }
            }
        };
        cat.Children.Add(body);

        // Articulated hindquarters pivoting from the waist for fluid spine flex & sway.
        var hind = new Model3DGroup
        {
            Transform = new Transform3DGroup
            {
                Children =
                {
                    new RotateTransform3D(spineArch, 0, -.22, -.20),
                    new RotateTransform3D(spineSway, 0, -.22, -.20)
                }
            }
        };
        body.Children.Add(hind);

        var face = new Model3DGroup
        {
            Transform = new Transform3DGroup
            {
                Children =
                {
                    new RotateTransform3D(headPitch, 0, .64, .66),
                    new RotateTransform3D(headTilt, 0, .78, .72),
                    new RotateTransform3D(headYaw, 0, .78, .72),
                    headOffset
                }
            }
        };
        body.Children.Add(face);
        Color fur = coat.Fur;
        Color accent = coat.Socks;
        Color pink = Color.FromRgb(250, 141, 151);
        var torso = new Transform3DGroup();
        torso.Children.Add(new ScaleTransform3D(.66, 1.10, .63));
        torso.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), -90)));
        torso.Children.Add(new TranslateTransform3D(0, -.22, -.19));
        body.Children.Add(new GeometryModel3D(Skull, coat.Back()) { Transform = torso });
        Ball(body, accent, 0, -.23, .40, .49, .54, .56);
        Ball(body, fur, 0, .18, .47, .54, .57, .47);

        openEyes = coat.Face(false);
        closedEyes = new Lazy<Material>(() => coat.Face(true));
        head = new GeometryModel3D(Skull, openEyes)
        {
            Transform = new MatrixTransform3D(new Matrix3D(
                .98, 0, 0, 0, 0, .81, 0, 0, 0, 0, .79, 0, 0, .62, .72, 1))
        };
        face.Children.Add(head);
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            var earRot = earTwitch[i] = new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0);
            var earGroup = new Model3DGroup { Transform = new RotateTransform3D(earRot, side * .56, 1.04, .68) };
            face.Children.Add(earGroup);
            var earColor = white && side == 1 ? coat.Stripe : fur;
            Shape(earGroup, PointedEar, earColor, side * .56, 1.01, .68, .45, .77, .46, -side * 20);
            Shape(earGroup, PointedEar, pink, side * .622, 1.12, .84, .302, .49, .28, -side * 20);

            Color whisker = white || orange ? Color.FromRgb(112, 78, 76) : accent;
            for (int line = 0; line < 2; line++)
                Ball(face, whisker, side * .872, .35 - line * .10, 1.21, .305, .017, .017,
                    side * (5 - 15 * line), 0, side * 23);

            for (int leg = 0; leg < 2; leg++)
            {
                int idx = leg * 2 + i;
                double x = side * (leg == 0 ? .32 : .35);
                double y = leg == 0 ? -.28 : -.26;
                double z = leg == 0 ? .46 : -.74;
                double upperLen = .48;
                double lowerLen = .46;
                double kneeY = y - upperLen + .05;

                var uRot = upperLeg[idx] = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
                var lRot = lowerLeg[idx] = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
                var shift = legShift[idx] = new TranslateTransform3D();

                var upperGroup = new Model3DGroup
                {
                    Transform = new Transform3DGroup
                    {
                        Children = { new RotateTransform3D(uRot, x, y, z), shift }
                    }
                };
                (leg == 0 ? body : hind).Children.Add(upperGroup);
                Ball(upperGroup, fur, x, y, z, .222, .22, .23);
                Shape(upperGroup, SleekLimb, fur, x, y, z, leg == 0 ? .216 : .25, upperLen, leg == 0 ? .225 : .27);
                Ball(upperGroup, fur, x, kneeY, z, .164, .162, .17);

                var lowerGroup = new Model3DGroup { Transform = new RotateTransform3D(lRot, x, kneeY, z) };
                upperGroup.Children.Add(lowerGroup);
                Shape(lowerGroup, SleekLimb, fur, x, kneeY, z, .17, lowerLen, .17);
                Ball(lowerGroup, accent, x, kneeY - lowerLen + .02, z + .05, .191, .15, .24);
            }
        }

        // Plush, natural S-curved cat tail emerging smoothly out of the rump.
        var tailGroup = new Model3DGroup
        {
            Transform = new Transform3DGroup
            {
                Children =
                {
                    new RotateTransform3D(tailPitch, 0, -.06, -1.12),
                    new RotateTransform3D(tailRoll, 0, -.06, -1.12),
                    new RotateTransform3D(tailYaw, 0, -.06, -1.12)
                }
            }
        };
        hind.Children.Add(tailGroup);
        // Continuous normals at the boundaries of the coat's tail rings.
        for (int i = 0; i < 6; i++)
        {
            Color color = i == 5 ? (white ? coat.Stripe : accent)
                : !white && i % 2 == 1 ? coat.Stripe : fur;
            Shape(tailGroup, MakeTail(i * 4, (i + 1) * 4), color, 0, -.06, -1.12, 1, 1, 1);
        }

        Pose(white ? 23 : orange ? -27 : 32, 0, 0, 0);
    }

    public void Pose(double direction, double cycle, double run, double play, double lie = 0)
    {
        facing.Angle = direction;
        double phase = Math.Tau * cycle;
        double sway = Math.Sin(phase);
        double gather = Math.Cos(phase);
        double tap = (.5 - .5 * gather) * play;
        double lieRight = .5 - .5 * gather;
        double lieLeft = 1 - lieRight;
        head.Material = play + lie > .9 && cycle >= .82 && cycle < .92 ? closedEyes.Value : openEyes;

        // The shoulders rise twice per stride as diagonal pairs of paws pass each other.
        double rise = .5 + .5 * Math.Cos(2 * phase);
        bodyStretch.ScaleZ = 1 + .035 * (1 - rise) * run + .05 * lie;
        bodyStretch.ScaleY = 1 - .028 * rise * run - .08 * lie;
        bodyPitch.Angle = 3 * sway * run + 6 * play + 4 * tap + 3 * lie;
        bodyRoll.Angle = 3 * gather * run + 4 * sway * play + (6 + 4 * sway) * lie;
        bounce.OffsetY = .095 * rise * run - .05 * play - .04 * tap - .47 * lie;
        spineArch.Angle = 3 * sway * run - 4 * play - 3 * lie;
        spineSway.Angle = 4 * gather * run + 7 * sway * play + 6 * sway * lie;

        headOffset.OffsetY = -.04 * rise * run - .06 * play - .04 * tap - .12 * lie;
        headOffset.OffsetZ = .035 * sway * run + .10 * play + .12 * lie;
        headPitch.Angle = -17 - 2 * sway * run - 4 * play - 3 * tap - 4 * lie;
        headTilt.Angle = -2 * gather * run + 7 * sway * play + 8 * sway * lie;
        headYaw.Angle = 7 * sway * lie - 6 * tap;
        earTwitch[0].Angle = 4 * sway * run + 9 * tap + 7 * sway * lie;
        earTwitch[1].Angle = -4 * sway * run - 6 * tap + 5 * sway * lie;

        tailYaw.Angle = 34 + 21 * sway * lie + 19 * sway * play + 11 * sway * run;
        tailPitch.Angle = (-17 + 6 * sway) * run + 7 * tap - (22 + 8 * gather) * lie;
        tailRoll.Angle = 11 * gather * run + 12 * gather * play + 18 * gather * lie;

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            double step = phase + (i is 1 or 2 ? Math.PI : 0) + (front ? 0 : .34);
            double swing = Math.Sin(step);
            double lift = Math.Max(0, Math.Cos(step));
            // Elbows fold back, hind knees forward. Counter-rotate the upper leg to keep
            // the foot under its shoulder/hip at mid stance.
            double bend = (front ? -1 : 1) * (12 + 50 * lift);
            upperLeg[i].Angle = (-34 * swing - bend * .5) * run;
            lowerLeg[i].Angle = bend * run;
            legShift[i].OffsetY = (.086 * lift - .08 * swing * swing) * run;
        }

        // Upright play: crouch slightly on hind legs, reach right front paw high and flick wrist at yarn.
        upperLeg[2].Angle -= 16 * play;
        lowerLeg[2].Angle += 24 * play;
        upperLeg[3].Angle -= 16 * play;
        lowerLeg[3].Angle += 24 * play;
        upperLeg[0].Angle += 8 * play;
        upperLeg[1].Angle -= 72 * tap;
        lowerLeg[1].Angle += (32 - 38 * tap) * play;
        legShift[1].OffsetY += .16 * tap;

        // Lying down play: fold hind legs neatly at knee, alternate flexing front paws to roll & bat yarn.
        upperLeg[2].Angle -= 78 * lie;
        lowerLeg[2].Angle += 68 * lie;
        upperLeg[3].Angle -= 78 * lie;
        lowerLeg[3].Angle += 68 * lie;
        legShift[2].OffsetY += .14 * lie;
        legShift[3].OffsetY += .14 * lie;

        upperLeg[0].Angle -= (58 + 28 * lieLeft) * lie;
        lowerLeg[0].Angle += (26 - 24 * lieLeft) * lie;
        legShift[0].OffsetY += (.12 + .12 * lieLeft) * lie;

        upperLeg[1].Angle -= (58 + 28 * lieRight) * lie;
        lowerLeg[1].Angle += (26 - 24 * lieRight) * lie;
        legShift[1].OffsetY += (.12 + .12 * lieRight) * lie;
    }

    private static void Ball(Model3DGroup parent, Color color, double x, double y, double z,
        double width, double height, double depth, double rotZ = 0, double rotX = 0, double rotY = 0)
        => Shape(parent, Sphere, color, x, y, z, width, height, depth, rotZ, rotX, rotY);

    private static void Shape(Model3DGroup parent, MeshGeometry3D mesh, Color color, double x, double y, double z,
        double width, double height, double depth, double rotZ = 0, double rotX = 0, double rotY = 0)
    {
        var transform = new Transform3DGroup();
        transform.Children.Add(new ScaleTransform3D(width, height, depth));
        if (rotZ != 0)
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), rotZ)));
        if (rotX != 0)
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), rotX)));
        if (rotY != 0)
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), rotY)));
        transform.Children.Add(new TranslateTransform3D(x, y, z));
        parent.Children.Add(new GeometryModel3D(mesh, new DiffuseMaterial(new SolidColorBrush(color)))
        { Transform = transform });
    }

    private static MeshGeometry3D MakeSphere(int slices = 20, int rings = 14)
    {
        var mesh = new MeshGeometry3D();
        for (int row = 0; row <= rings; row++)
        {
            double latitude = Math.PI * (row / (double)rings - .5);
            for (int col = 0; col <= slices; col++)
            {
                double longitude = Math.Tau * col / slices - Math.PI / 2;
                mesh.TextureCoordinates.Add(new Point(1 - col / (double)slices, .5 - Math.Sin(latitude) * .5));
                var normal = new Vector3D(Math.Cos(latitude) * Math.Cos(longitude),
                    Math.Sin(latitude), Math.Cos(latitude) * Math.Sin(longitude));
                mesh.Positions.Add((Point3D)normal);
                mesh.Normals.Add(normal);
                if (row == 0 || col == 0) continue;
                int a = (row - 1) * (slices + 1) + col - 1;
                int b = a + slices + 1;
                foreach (int index in new[] { a, b, a + 1, a + 1, b, b + 1 })
                    mesh.TriangleIndices.Add(index);
            }
        }
        mesh.Freeze();
        return mesh;
    }

    // Smooth pointed triangular ear lofted from y=0 (base) to y=1 (soft point).
    private static MeshGeometry3D MakeEar()
    {
        const int slices = 18;
        const int rings = 12;
        var mesh = new MeshGeometry3D();
        for (int row = 0; row <= rings; row++)
        {
            double t = row / (double)rings;
            double radius = Math.Pow(1 - t, .69);
            for (int col = 0; col <= slices; col++)
            {
                double a = Math.Tau * col / slices;
                double cx = Math.Cos(a);
                double cz = Math.Sin(a);
                mesh.Positions.Add(new Point3D(cx * radius, t, cz * radius * 0.72));
                var n = new Vector3D(cx, 0.35, cz);
                n.Normalize();
                mesh.Normals.Add(n);
                if (row == 0 || col == 0) continue;
                int p = (row - 1) * (slices + 1) + col - 1;
                int q = p + slices + 1;
                foreach (int idx in new[] { p, q, p + 1, p + 1, q, q + 1 })
                    mesh.TriangleIndices.Add(idx);
            }
        }
        mesh.Freeze();
        return mesh;
    }

    // Slender tapered leg segment hanging downward from pivot y=0 to y=-1.
    private static MeshGeometry3D MakeLimb()
    {
        const int slices = 16;
        const int rings = 10;
        var mesh = new MeshGeometry3D();
        for (int row = 0; row <= rings; row++)
        {
            double t = row / (double)rings;
            double y = -t;
            double r = (1 - 0.25 * t) * (row == 0 ? 0.88 : 1.0);
            for (int col = 0; col <= slices; col++)
            {
                double a = Math.Tau * col / slices;
                double cx = Math.Cos(a);
                double cz = Math.Sin(a);
                mesh.Positions.Add(new Point3D(cx * r, y, cz * r));
                mesh.Normals.Add(new Vector3D(cx, row == 0 ? 0.5 : 0, cz));
                if (row == 0 || col == 0) continue;
                int p = (row - 1) * (slices + 1) + col - 1;
                int q = p + slices + 1;
                foreach (int idx in new[] { p, p + 1, q, p + 1, q + 1, q })
                    mesh.TriangleIndices.Add(idx);
            }
        }
        mesh.Freeze();
        return mesh;
    }

    private static Point3D TailSpine(double t)
    {
        // Natural relaxed cat S-curve: sweeps gently backward from the rump, then curls softly up.
        double x = -.36 * Math.Sin(t * Math.PI * .80);
        double y = 1.30 * Math.Pow(t, 1.18) + .18 * Math.Sin(t * Math.PI);
        double z = -.90 * Math.Sin(t * 2.15) + .28 * t * t * t;
        return new Point3D(x, y, z);
    }

    // Plush tapered cat tail with a natural rounded fluffy tip.
    private static MeshGeometry3D MakeTail(int first, int last)
    {
        const int slices = 16;
        const int rings = 24;
        var mesh = new MeshGeometry3D();

        for (int row = first; row <= last; row++)
        {
            double t = row / (double)rings;
            Point3D center = TailSpine(t);
            Point3D next = TailSpine(Math.Min(1, t + .01));
            Point3D prev = TailSpine(Math.Max(0, t - .01));
            Vector3D tangent = next - prev;
            tangent.Normalize();
            Vector3D side = Vector3D.CrossProduct(tangent, new Vector3D(1, 0, 0));
            if (side.LengthSquared < 1e-4) side = new Vector3D(0, 0, 1);
            side.Normalize();
            Vector3D binormal = Vector3D.CrossProduct(side, tangent);
            binormal.Normalize();

            // Plush thickness along the tail, rounding softly into a natural tip over the last 10%.
            double baseR = 0.165 - 0.045 * t;
            double cap = Math.Max(0, (t - .875) / .125);
            double tipCap = Math.Sqrt(1 - cap * cap);
            double r = Math.Max(0.01, baseR * tipCap);
            for (int col = 0; col <= slices; col++)
            {
                double a = Math.Tau * col / slices;
                Vector3D n = side * Math.Cos(a) + binormal * Math.Sin(a);
                mesh.Positions.Add(center + n * r);
                mesh.Normals.Add(n * tipCap + tangent * cap);
                if (row == first || col == 0) continue;
                int p = (row - first - 1) * (slices + 1) + col - 1;
                int q = p + slices + 1;
                foreach (int idx in new[] { p, q, p + 1, p + 1, q, q + 1 })
                    mesh.TriangleIndices.Add(idx);
            }
        }
        mesh.Freeze();
        return mesh;
    }
}
