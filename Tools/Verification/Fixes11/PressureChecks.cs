using System;
using System.Linq;
using Sprint2.Robots;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEditor;

public static class PressureChecks
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Edit Mode only");
        using var sphere = Unity.Physics.SphereCollider.Create(new SphereGeometry { Radius = 1.1f });
        using var wall = Unity.Physics.BoxCollider.Create(new BoxGeometry
        {
            Size = new float3(.45f, 35, .9f), Orientation = quaternion.identity, BevelRadius = .01f
        });
        using var world = new World("Contact stress", WorldFlags.Editor);
        var systems = DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default)
            .Where(s => s.Namespace != null && s.Namespace.StartsWith("Unity.Physics")).ToArray();
        DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, systems);
        var physics = world.GetExistingSystemManaged<PhysicsSystemGroup>();
        var before = world.GetOrCreateSystemManaged<RobotPlanarMotionSystem>();
        var after = world.GetOrCreateSystemManaged<RobotCollisionSystem>();
        var em = world.EntityManager;
        Entity Body(float3 position, BlobAssetReference<Collider> shape)
        {
            var e = em.CreateEntity(typeof(LocalTransform), typeof(LocalToWorld), typeof(PhysicsCollider), typeof(PhysicsWorldIndex));
            em.SetComponentData(e, LocalTransform.FromPosition(position));
            em.SetComponentData(e, new LocalToWorld { Value = float4x4.Translate(position) });
            em.SetComponentData(e, new PhysicsCollider { Value = shape });
            return e;
        }

        Body(new float3(0,0,.12f), wall);
        var bots = new Entity[9];
        for (int i = 0; i < bots.Length; i++)
        {
            var bot = bots[i] = Body(new float3(-2 - 2.4f*(i/3), (i%3-1)*2.4f,0), sphere);
            em.AddComponentData(bot, new RobotIdentity { Slot = i });
            em.AddComponentData(bot, new RobotMotion { Radius = 1.1f });
            em.AddComponentData(bot, new PhysicsGravityFactor());
            em.AddComponentData(bot, new PhysicsVelocity());
            var mass = PhysicsMass.CreateDynamic(MassProperties.UnitSphere,1);
            mass.InverseInertia = float3.zero;
            em.AddComponentData(bot, mass);
        }

        const float dt = 1f/60;
        float maxX = -100, minGap = 100;
        for (int step = 0; step < 1800; step++)
        {
            world.SetTime(new TimeData(step*dt,dt));
            for (int i = 0; i < bots.Length; i++)
            {
                var position = em.GetComponentData<LocalTransform>(bots[i]).Position;
                var push = math.normalizesafe(new float3(1,0,0)-position) * (step % 71 == i ? 22 : 4);
                push.z = step % 17 == i ? 12 : 0;
                em.SetComponentData(bots[i], new PhysicsVelocity { Linear = push });
            }
            before.Update();
            physics.Update();
            after.Update();
            for (int i = 0; i < bots.Length; i++)
            {
                var position = em.GetComponentData<LocalTransform>(bots[i]).Position;
                if (position.z != 0 || !math.all(math.isfinite(position))) throw new Exception("Off plane at " + step);
                maxX = math.max(maxX, position.x);
                for (int j = 0; j < i; j++)
                    minGap = math.min(minGap, math.distance(position, em.GetComponentData<LocalTransform>(bots[j]).Position));
            }
        }
        if (maxX < -1.7f || maxX > -.9f || minGap < 1.65f)
            throw new Exception($"Invalid contact: max X {maxX}, minimum separation {minGap}");
        return $"PASS: 9 robots, 1800 fixed steps, max X {maxX}, minimum separation {minGap}, no Z drift";
    }
}
