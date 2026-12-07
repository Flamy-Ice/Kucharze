#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Exercises the first interaction rules in an isolated area without changing the authored level.
public static class RestaurantInteractionValidation
{
    public static void RunBatch()
    {
        RestaurantInteractionSetup.PrepareBatch();
        CheckRules();
        RestaurantCookingValidation.CheckRules();
        RestaurantBurgerValidation.CheckRules();
        RestaurantMatchaValidation.CheckRules();
        RestaurantInteractionSetup.BuildTest();
    }

    public static void PlayBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("PlayBatch is for an isolated test editor.");
        RestaurantInteractionSetup.PrepareBatch();
        CheckRules();
        RestaurantCookingValidation.CheckRules();
        RestaurantBurgerValidation.CheckRules();
        RestaurantMatchaValidation.CheckRules();
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Tools/Kucharze/Restaurant/Validate Ingredient Rules")]
    public static void CheckRules()
    {
        RestaurantItemCatalog catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        Require(catalog != null && catalog.Find(1) != null, "Prepare ingredient interaction first.");
        var root = new GameObject("Temporary restaurant rule checks");
        root.transform.position = new Vector3(1000, 0, 1000);
        try
        {
            RestaurantCarrier first = Actor(root, "First", new Vector3(-0.3f, 1.08f, 0), catalog);
            RestaurantCarrier second = Actor(root, "Second", new Vector3(0.3f, 1.08f, 0), catalog);
            RestaurantStation supply = Station(root, "Supply", catalog, true);
            RestaurantStation counter = Station(root, "Counter", catalog, false);
            Require(!RestaurantInteractionRules.CanInteract(first, counter), "Empty hands and an empty counter advertised pickup.");
            Require(RestaurantInteractionRules.CanInteract(first, supply) && first.Item.IsEmpty, "Source preview failed or mutated the hands.");
            Require(RestaurantInteractionRules.TryInteract(first, supply), "Could not take raw meat from supply.");
            ulong firstId = first.Item.Identifier;
            Require(RestaurantInteractionRules.TryInteract(first, supply) && first.Item.IsEmpty, "Returning raw meat did not free the hands.");
            Require(RestaurantInteractionRules.TryInteract(first, supply) && first.Item.Identifier != firstId, "Retrieving returned stock reused a retired item identity.");
            firstId = first.Item.Identifier;
            Require(RestaurantInteractionRules.CanInteract(first, counter) && RestaurantInteractionRules.CanInteract(first, supply), "Placement or return was not advertised.");
            Require(RestaurantInteractionRules.TryInteract(second, supply) && second.Item.Identifier != firstId, "Supplied ingredients did not have separate identities.");
            bool atomic = true;
            first.ItemChanged += () => { if (first.Item.IsEmpty && counter.Item.IsEmpty) atomic = false; };
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Could not place meat on counter.");
            Require(atomic && first.Item.IsEmpty && counter.Item.Identifier == firstId, "Transfer exposed an incomplete ownership state.");
            Require(!RestaurantInteractionRules.TryInteract(second, counter), "An occupied counter accepted a second ingredient.");
            Require(!RestaurantInteractionRules.CanInteract(second, counter) && RestaurantInteractionRules.CanInteract(first, counter), "Occupied incompatible counter or available pickup preview is wrong.");
            Require(RestaurantInteractionRules.TryInteract(first, counter) && first.Item.Identifier == firstId && counter.Item.IsEmpty,
                "Pickup did not preserve ingredient identity.");
            RestaurantStation other = Station(root, "Other Counter", catalog, false);
            Require(RestaurantInteractionRules.TryInteract(second, other), "Second player could not place an independent ingredient.");
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Could not prepare contested pickup.");
            bool firstWon = RestaurantInteractionRules.TryInteract(first, counter);
            bool secondWon = RestaurantInteractionRules.TryInteract(second, counter);
            Require(firstWon != secondWon && counter.Item.IsEmpty, "Two players received the same counter ingredient.");
            Require(first.Item.Identifier == firstId && second.Item.IsEmpty, "Contested pickup changed item identity or duplicated ownership.");
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Could not restore the counter for validation.");
            Vector3 original = first.transform.position;
            first.transform.position += Vector3.back * 20;
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "An out-of-range actor interacted.");
            first.transform.position = original;
            first.transform.rotation = Quaternion.Euler(0, 180, 0);
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "An actor interacted behind its back.");
            first.transform.rotation = Quaternion.identity;
            first.SetAuthority(false);
            Require(RestaurantInteractionRules.CanInteract(first, counter), "Client preview incorrectly required authority.");
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "A replica changed authoritative items.");
            first.SetAuthority(true);
            counter.SetAuthority(false);
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "A replica station changed ownership.");
            counter.SetAuthority(true);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(root.transform, false);
            wall.transform.localPosition = new Vector3(0, 1, 0.9f);
            wall.transform.localScale = new Vector3(2, 2, 0.2f);
            Physics.SyncTransforms();
            Require(!RestaurantInteractionRules.CanInteract(first, counter), "Pickup preview ignored an obstructing wall.");
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "A player interacted through a wall.");
            Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Removing the wall did not restore interaction.");
            Debug.Log("PASS: fridge pickup/return, unique identities, atomic transfer, occupied counter, two-player contention, distance/facing/wall checks and replica authority.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static RestaurantCarrier Actor(GameObject root, string name, Vector3 position, RestaurantItemCatalog catalog)
    {
        var actor = new GameObject(name); actor.transform.SetParent(root.transform, false); actor.transform.localPosition = position;
        var carrier = actor.AddComponent<RestaurantCarrier>(); RestaurantInteractionSetup.SetReference(carrier, "catalog", catalog); return carrier;
    }
    private static RestaurantStation Station(GameObject root, string name, RestaurantItemCatalog catalog, bool supply)
    {
        var item = new GameObject(name); item.transform.SetParent(root.transform, false); item.transform.localPosition = new Vector3(0, 0, 1.8f);
        var station = item.AddComponent<RestaurantStation>();
        var settings = new SerializedObject(station); settings.FindProperty("kind").enumValueIndex = supply ? 1 : 0;
        settings.FindProperty("catalog").objectReferenceValue = catalog;
        settings.FindProperty("suppliedIngredient").objectReferenceValue = supply ? catalog.Find(1) : null;
        settings.ApplyModifiedPropertiesWithoutUndo(); return station;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
