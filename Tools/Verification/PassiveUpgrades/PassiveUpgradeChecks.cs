using System;
using Sprint2.Equipment;
using Sprint2.WorldObjects.Selection;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public static class PassiveUpgradeChecks
{
    public static string Run()
    {
        Check(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode only.");

        foreach (string name in new[] { "Builder", "Pusher", "Painter", "Dash" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Equipment/Prefabs/" + name + "Module.prefab");
            var collider = prefab.GetComponent<UnityEngine.SphereCollider>();
            Check(collider != null && collider.enabled && !collider.isTrigger && collider.providesContacts,
                name + " must have a solid contact collider.");
            Check(prefab.GetComponent<ModulePickupAuthoring>().Radius > 0.55f
                + collider.radius * prefab.transform.localScale.x * 1.8f,
                name + " must be collectible before its collider blocks the robot.");
        }

        foreach (string color in new[] { "Blue", "Red" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Robots/Prefabs/" + color + "Robot.prefab");
            Check(prefab.transform.Find("EquippedModule") == null, color + " still has a back icon.");
        }

        using var world = new World("Passive upgrade Edit Mode checks");
        var manager = world.EntityManager;
        var robot = manager.CreateEntity(typeof(RobotEquipment), typeof(LocalTransform));
        manager.SetComponentData(robot, LocalTransform.Identity);
        manager.AddBuffer<CollectedUpgrade>(robot);
        var painter = Item(manager, ModuleKind.Painter, 1);
        var dash = Item(manager, ModuleKind.Dash, 2);
        var secondPainter = Item(manager, ModuleKind.Painter, 3);
        using var colliderBlob = Unity.Physics.SphereCollider.Create(new SphereGeometry
        {
            Center = float3.zero,
            Radius = 0.3f
        });
        foreach (var item in new[] { painter, dash, secondPainter })
            manager.SetComponentData(item, new PhysicsCollider { Value = colliderBlob });

        world.GetOrCreateSystemManaged<ModulePickupSystem>().Update();
        var upgrades = manager.GetBuffer<CollectedUpgrade>(robot);
        int painters = 0;
        int dashes = 0;
        foreach (var upgrade in upgrades)
        {
            if (upgrade.Kind == ModuleKind.Painter) painters++;
            if (upgrade.Kind == ModuleKind.Dash) dashes++;
        }
        Check(upgrades.Length == 3 && painters == 2 && dashes == 1, "Automatic pickup lost upgrades or duplicates.");
        foreach (var item in new[] { painter, dash, secondPainter })
        {
            Check(manager.GetComponentData<ModulePickup>(item).Collected, "A previous pickup was dropped.");
            Check(manager.GetComponentData<ObjectReferenceId>(item).Value == 0, "Collected item remains selectable.");
            Check(!manager.GetComponentData<PhysicsCollider>(item).Value.IsCreated, "Collected collider remains active.");
        }
        Check(!ModuleEquipment.TryCollect(manager, robot, painter, 1, true), "An item was collected twice.");

        manager.SetComponentData(robot, new RobotEquipment { AutoPickupDisabled = true });
        var manual = Item(manager, ModuleKind.Builder, 4);
        Check(!ModuleEquipment.TryCollect(manager, robot, manual, 1, false), "Disabled auto pickup was ignored.");
        Check(ModuleEquipment.TryCollect(manager, robot, manual, 1, true), "Explicit pickup failed with auto pickup off.");
        Check(manager.GetBuffer<CollectedUpgrade>(robot).Length == 4, "Explicit pickup replaced an upgrade.");
        var distant = Item(manager, ModuleKind.Pusher, 5);
        manager.SetComponentData(distant, LocalTransform.FromPosition(new float3(5, 0, 0)));
        Check(!ModuleEquipment.TryCollect(manager, robot, distant, 1, true), "A distant item was collected.");

        return "PASS: four solid pickup prefabs, two robots without back icons, automatic stacking of different and duplicate upgrades, no drops or double collection, collider removal, explicit pickup and distance checks. No Play Mode.";
    }

    private static Entity Item(EntityManager manager, ModuleKind kind, int id)
    {
        var item = manager.CreateEntity(typeof(ModulePickup), typeof(LocalTransform),
            typeof(ObjectReferenceId), typeof(PhysicsCollider));
        manager.SetComponentData(item, LocalTransform.Identity);
        manager.SetComponentData(item, new ModulePickup { Kind = kind, Radius = 1.1f });
        manager.SetComponentData(item, new ObjectReferenceId { Value = id });
        return item;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
