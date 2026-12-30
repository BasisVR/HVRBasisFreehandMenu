using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Basis.Scripts.BasisSdk.Cilbox;
using HVR.Freehand.Internal;
using HVR.Vixxy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HVR.Freehand.Tests
{
    // Menus made by a script of an avatar: only the player who wears the avatar has them, never in the Props page, only through the avatar's HVR Freehand Menu Items (Avatar page).
    public class AvatarMenuTests
    {
        private const int R = MenuHarness.Right;
        private const string Uuid = "5d0f6a3e-7c1b-4c2a-9e4f-2b8d1a6c3e70";
        private MenuHarness _m;
        private readonly List<GameObject> _objects = new List<GameObject>();
        private Transform _avatar;

        private sealed class AvatarScript : MonoBehaviour { }

        [SetUp]
        public void SetUp()
        {
            GameObject avatar = new GameObject("Fake avatar");
            _objects.Add(avatar);
            _avatar = avatar.transform;
            FreehandPlayers.FakeAvatars = new List<Transform> { _avatar };
            FreehandVixxy.Fake = new List<MonoBehaviour>();
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = true;
            FreehandVixxy.Fake = null;
            FreehandPlayers.FakeAvatars = null;
            FreehandPlayers.FakeWorn = null;
            _m?.Dispose();
            _m = null;
            foreach (GameObject o in _objects) if (o != null) Object.DestroyImmediate(o);
            _objects.Clear();
        }

        // A script of the avatar: its root menu "Outfit" (Glasses, and Accessories > Hat).
        private BasisFreehandMenuShim AddAvatarScript()
        {
            GameObject o = new GameObject("Avatar script");
            _objects.Add(o);
            o.transform.SetParent(_avatar, false);
            BasisFreehandMenuShim shim = new BasisFreehandMenuShim(o.AddComponent<AvatarScript>());
            shim.AddLocalization("en", new Dictionary<string, string> { { "root", "Outfit" }, { "glasses", "Glasses" }, { "more", "Accessories" }, { "hat", "Hat" } });
            MenuHarness.TestRootMenu root = new MenuHarness.TestRootMenu("outfit-menu", "root");
            root.Items.Add(MenuHarness.Listen(new FreehandItem("glasses") { ValueRaw = "ON" }, true));
            FreehandMenu sub = new FreehandMenu();
            sub.Items.Add(MenuHarness.Listen(new FreehandItem("hat"), true));
            root.Items.Add(new FreehandItem("more") { Flags = FreehandItemFlags.Submenu, Submenu = sub });
            Assert.IsTrue(shim.AddRoot(MenuHarness.AsRoot(Uuid, root)), "AddRoot refused the menu");
            if (_m != null) _m.Shims.Add(shim);   // (its texts are answered like a prop's)
            return shim;
        }

        private void AddFreehandItem(string objectName, string id)
        {
            GameObject o = new GameObject(objectName);
            _objects.Add(o);
            o.transform.SetParent(_avatar, false);
            HVRFreehandMenuItem item = o.AddComponent<HVRFreehandMenuItem>();
            item.id = id;
            FreehandVixxy.Fake.Add(item);
        }

        private void AddVixxyItem(string objectName)
        {
            GameObject o = new GameObject(objectName);
            _objects.Add(o);
            o.transform.SetParent(_avatar, false);
            o.SetActive(false);   // (the Awake of a control needs an avatar)
            o.AddComponent<HVRVixxyControl>();
            FreehandVixxy.Fake.Add(o.AddComponent<HVRVixxyMenuItem>());
        }

        private HVRVixxyMenuItem AddVixxyItem(string objectName, params (string title, float value)[] choices)
        {
            AddVixxyItem(objectName);
            HVRVixxyMenuItem item = (HVRVixxyMenuItem)FreehandVixxy.Fake[FreehandVixxy.Fake.Count - 1];
            HVRVixxyControl control = item.GetComponent<HVRVixxyControl>();
            control.choices = Array.ConvertAll(choices, c => new HVRVixxyChoiceControl { title = c.title, value = c.value });
            typeof(HVRVixxyMenuItem).GetField("control", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(item, control);   // (the item finds it when the avatar is ready)
            return item;
        }

        private bool InPropsPage(BasisFreehandMenuShim shim)
        {
            FreehandMenuRegistry r = _m.Menu._registry;
            r.Sort();
            for (int i = 0; i < r.OrderCount; i++) if (r.Prop[r.Order[i]] == shim) return true;
            return false;
        }

        [UnityTest]
        public IEnumerator AvatarScriptMenus_AreShownByTheFreehandMenuItems_NotInProps()
        {
            FreehandPlayers.FakeWorn = _avatar;
            AddFreehandItem("By UUID", Uuid);           // the root menu
            AddFreehandItem("By menu id", "more");      // the sub-menu
            AddFreehandItem("By item id", "glasses");   // one item
            AddFreehandItem("Unknown", "no-such-id");   // nothing: no row
            AddVixxyItem("Ears");
            yield return MenuHarness.Create(false, m => _m = m);
            BasisFreehandMenuShim shim = AddAvatarScript();
            Assert.IsTrue(shim.IsRegistered(), "the worn avatar's menu is registered");
            Assert.IsFalse(InPropsPage(shim), "an avatar's menu is not in the Props page");
            yield return _m.Settle();

            yield return _m.Open(R);
            yield return _m.ClickLabel("Avatar");
            yield return _m.Settle();
            List<string> labels = _m.ItemLabels(R);
            CollectionAssert.Contains(labels, "Outfit", _m.Describe(R));
            CollectionAssert.Contains(labels, "Accessories", _m.Describe(R));
            CollectionAssert.Contains(labels, "Glasses", _m.Describe(R));
            CollectionAssert.Contains(labels, "Ears", _m.Describe(R));
            CollectionAssert.DoesNotContain(labels, "no-such-id", _m.Describe(R));

            MenuHarness.Events(shim);   // (nothing before the click)
            yield return _m.ClickLabel("Glasses");
            CollectionAssert.Contains(MenuHarness.Events(shim), "Press glasses RightHand", "the row is the item: a click presses it");

            yield return _m.ClickLabel("Accessories");
            StringAssert.Contains("Accessories", _m.Title(R), _m.Describe(R));
            Assert.IsNotNull(_m.FindLabel(R, "Hat"), _m.Describe(R));
            yield return _m.ClickSlot(MenuHarness.SlotBack);
            Assert.IsNotNull(_m.FindLabel(R, "Ears"), "< Back goes to the Avatar page\n" + _m.Describe(R));

            yield return _m.ClickLabel("Outfit");
            StringAssert.Contains("Outfit", _m.Title(R), _m.Describe(R));
            Assert.IsNotNull(_m.FindLabel(R, "Glasses"), _m.Describe(R));
        }

        [UnityTest]
        public IEnumerator AvatarScriptMenu_OfAnAvatarNotWorn_IsRefused_UntilItIsWorn()
        {
            FreehandPlayers.FakeWorn = null;   // another player's avatar
            yield return MenuHarness.Create(false, m => _m = m);
            BasisFreehandMenuShim shim = AddAvatarScript();
            Assert.IsFalse(shim.IsRegistered(), "another player's avatar: the menu is refused");
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until) yield return _m.Frames(1);   // (the menu ticks: it asks again every 0.5 s)
            Assert.IsFalse(shim.IsRegistered(), "still refused");

            FreehandPlayers.FakeWorn = _avatar;   // (the avatar turns out to be the local player's)
            until = Time.realtimeSinceStartup + 5f;
            while (!shim.IsRegistered() && Time.realtimeSinceStartup < until) yield return _m.Frames(1);
            Assert.IsTrue(shim.IsRegistered(), "the menu asks again and is registered once the avatar is worn");
            Assert.IsFalse(InPropsPage(shim));
        }

        [UnityTest]
        public IEnumerator AvatarScriptShim_OfANonWearer_RaisesNothing()
        {
            FreehandPlayers.FakeWorn = null;   // another player's avatar
            yield return MenuHarness.Create(false, m => _m = m);
            BasisFreehandMenuShim shim = AddAvatarScript();
            List<string> icons = new List<string>();
            shim.OnIconRequested += icons.Add;
            shim.PushInteraction("glasses", FreehandHand.RightHand, FreehandInteractionEventType.Press);
            shim.PushInteraction("hat", FreehandHand.RightHand, FreehandInteractionEventType.Press);
            shim.PushIconRequest("picture");
            yield return _m.Frames(5);
            CollectionAssert.IsEmpty(MenuHarness.Events(shim), "PumpEvents calls no listener on a non-wearer's client");
            CollectionAssert.IsEmpty(icons, "no icon request either");
            Assert.IsFalse(shim.IsRegistered());

            FreehandPlayers.FakeWorn = _avatar;   // worn: the same shim works
            float until = Time.realtimeSinceStartup + 5f;
            while (!shim.IsRegistered() && Time.realtimeSinceStartup < until) yield return _m.Frames(1);
            Assert.IsTrue(shim.IsRegistered());
            shim.PushInteraction("glasses", FreehandHand.RightHand, FreehandInteractionEventType.Press);
            CollectionAssert.AreEqual(new[] { "Press glasses RightHand" }, MenuHarness.Events(shim), "nothing queued while it was not worn is raised later");
        }

        [UnityTest]
        public IEnumerator AvatarScriptMenu_IsWithdrawn_WhenTheAvatarIsNoLongerWorn()
        {
            FreehandPlayers.FakeWorn = _avatar;
            yield return MenuHarness.Create(false, m => _m = m);
            BasisFreehandMenuShim shim = AddAvatarScript();
            Assert.IsTrue(shim.IsRegistered());
            FreehandPlayers.FakeWorn = null;
            float until = Time.realtimeSinceStartup + 5f;
            while (shim.IsRegistered() && Time.realtimeSinceStartup < until) yield return _m.Frames(1);
            Assert.IsFalse(shim.IsRegistered(), "the menu is taken back once the avatar is not worn");
            for (int i = 0; i < FreehandMenuRegistry.MaxProps; i++) Assert.AreNotSame(shim, _m.Menu._registry.Prop[i], "the menu forgot it");
            shim.PushInteraction("glasses", FreehandHand.RightHand, FreehandInteractionEventType.Press);
            CollectionAssert.IsEmpty(MenuHarness.Events(shim));

            FreehandPlayers.FakeWorn = _avatar;
            until = Time.realtimeSinceStartup + 5f;
            while (!shim.IsRegistered() && Time.realtimeSinceStartup < until) yield return _m.Frames(1);
            Assert.IsTrue(shim.IsRegistered(), "worn again: the menus come back");
        }

        [Test]
        public void ChoicesWithoutAName_AreNotShown_WhenTwoOrMoreHaveOne()
        {
            HVRVixxyMenuItem item = AddVixxyItem("Blush", ("OFF", 0f), ("", 0.01f), ("ON", 1f));
            Assert.AreEqual(2, FreehandVixxy.ChoiceCount(item));
            Assert.AreEqual("OFF", FreehandVixxy.ChoiceTitle(item, 0));
            Assert.AreEqual("ON", FreehandVixxy.ChoiceTitle(item, 1));
            Assert.AreEqual(1f, FreehandVixxy.ChoiceValue(item, 1));
            Assert.AreEqual(string.Empty, FreehandVixxy.ChoiceTitle(item, 2));
            Assert.AreEqual(0f, FreehandVixxy.ChoiceValue(item, 2));
            Assert.AreEqual(string.Empty, FreehandVixxy.ChoiceTitle(item, -1));

            item = AddVixxyItem("Four", (null, -1f), ("Low", 0f), ("  ", 0.5f), ("High", 1f), ("Highest", 2f));
            Assert.AreEqual(3, FreehandVixxy.ChoiceCount(item));
            Assert.AreEqual(2f, FreehandVixxy.ChoiceValue(item, 2));
            Assert.AreEqual(-1f, FreehandVixxy.MinValue(item), "the range of a slider is the one of all the choices");
            Assert.AreEqual(2f, FreehandVixxy.MaxValue(item));
        }

        [Test]
        public void ChoicesWithoutAName_AreShown_WhenFewerThanTwoHaveOne_OrThereAreOnlyTwo()
        {
            Assert.AreEqual(3, FreehandVixxy.ChoiceCount(AddVixxyItem("One name", ("OFF", 0f), ("", 1f), ("", 2f))));
            Assert.AreEqual(3, FreehandVixxy.ChoiceCount(AddVixxyItem("No name", ("", 0f), ("", 1f), ("", 2f))));
            HVRVixxyMenuItem two = AddVixxyItem("Two", ("", 0f), ("ON", 1f));
            Assert.AreEqual(2, FreehandVixxy.ChoiceCount(two));
            Assert.AreEqual("ON", FreehandVixxy.ChoiceTitle(two, 1));
        }

        [UnityTest]
        public IEnumerator AControlWithTwoNamedChoicesOfThree_IsAToggle()
        {
            FreehandPlayers.FakeWorn = _avatar;
            HVRVixxyMenuItem blush = AddVixxyItem("Blush", ("OFF", 0f), ("", 0.01f), ("ON", 1f));
            HVRVixxyMenuItem size = AddVixxyItem("Size", ("Small", 0f), ("", 0.5f), ("Medium", 1f), ("Large", 2f));
            yield return MenuHarness.Create(false, m => _m = m);
            yield return _m.Settle();
            yield return _m.Open(R);
            yield return _m.ClickLabel("Avatar");
            yield return _m.Settle();

            yield return _m.ClickLabel("Blush");
            Assert.AreEqual(1f, blush.GetValue(), "a click goes to the other named choice\n" + _m.Describe(R));
            Assert.IsNotNull(_m.FindLabel(R, "Blush"), "it does not open a page\n" + _m.Describe(R));
            yield return _m.ClickLabel("Blush");
            Assert.AreEqual(0f, blush.GetValue(), _m.Describe(R));

            yield return _m.ClickLabel("Size");
            StringAssert.Contains("Size", _m.Title(R), "three named choices: a page\n" + _m.Describe(R));
            Assert.AreEqual(3, _m.ItemLabels(R).Count, _m.Describe(R));
            yield return _m.ClickLabel("Large");
            Assert.AreEqual(2f, size.GetValue(), _m.Describe(R));
        }

        [Test]
        public void TheShim_IsAllowedInAvatarScripts()
        {
            List<string> missing = new List<string>();
            foreach (Type t in typeof(BasisFreehandMenuShim).Assembly.GetTypes())
            {
                BasisCilboxAllowAttribute allow = t.GetCustomAttribute<BasisCilboxAllowAttribute>(false);
                if (allow != null && (allow.Boxes & BasisCilboxBoxes.Avatar) == 0) missing.Add(t.FullName);
            }
            CollectionAssert.IsEmpty(missing, "types allowed in worlds and props but not in avatars");
        }
    }
}
