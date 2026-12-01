using System.Reflection;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Biblioteca de ações (spec 115, T004): registro sem duplicata, remoção bloqueada quando publicada.
    public sealed class StudioActionPublisherTests
    {
        private StudioActionLibrary library;
        private readonly System.Collections.Generic.List<Object> created = new System.Collections.Generic.List<Object>();

        [SetUp] public void Setup()
        {
            library = ScriptableObject.CreateInstance<StudioActionLibrary>();
            created.Add(library);
        }

        [TearDown] public void Cleanup()
        {
            foreach (var item in created) if (item) Object.DestroyImmediate(item);
            created.Clear();
        }

        private StudioAction NewAction(string actionId)
        {
            var action = ScriptableObject.CreateInstance<StudioAction>();
            created.Add(action);
            typeof(StudioAction).GetField("actionId", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(action, actionId);
            return action;
        }

        [Test] public void RegisterAddsActionOnce()
        {
            var action = NewAction("11111111-1111-4111-8111-111111111111");
            Assert.That(library.TryRegister(action, out string reason), Is.True, reason);
            Assert.That(library.Actions.Count, Is.EqualTo(1));
            Assert.That(library.Find(action.ActionId), Is.SameAs(action));
        }

        [Test] public void RegisteringSameIdAgainDoesNotDuplicate()
        {
            var first = NewAction("22222222-2222-4222-8222-222222222222");
            var second = NewAction("22222222-2222-4222-8222-222222222222");
            library.TryRegister(first, out _);
            Assert.That(library.TryRegister(second, out string reason), Is.True, reason);
            Assert.That(library.Actions.Count, Is.EqualTo(1), "mesmo ActionId não pode duplicar");
            Assert.That(library.Find(first.ActionId), Is.SameAs(second), "a revisão nova substitui a antiga");
        }

        [Test] public void RegisterRejectsEmptyIdAndNull()
        {
            Assert.That(library.TryRegister(null, out string nullReason), Is.False);
            Assert.That(nullReason, Is.EqualTo("studio_action_invalid"));
            var empty = NewAction("");
            Assert.That(library.TryRegister(empty, out string emptyReason), Is.False);
            Assert.That(emptyReason, Is.EqualTo("studio_action_invalid"));
            Assert.That(library.Actions.Count, Is.EqualTo(0));
        }

        [Test] public void RemoveBlockedWhenPublished()
        {
            var action = NewAction("33333333-3333-4333-8333-333333333333");
            library.TryRegister(action, out _);
            Assert.That(library.TryRemove(action.ActionId, true, out string reason), Is.False);
            Assert.That(reason, Is.EqualTo("studio_action_in_use"));
            Assert.That(library.Actions.Count, Is.EqualTo(1), "nada removido enquanto publicada");
        }

        [Test] public void RemoveWhenNotPublishedAndUnknownIsReported()
        {
            var action = NewAction("44444444-4444-4444-8444-444444444444");
            library.TryRegister(action, out _);
            Assert.That(library.TryRemove(action.ActionId, false, out string ok), Is.True, ok);
            Assert.That(library.Actions.Count, Is.EqualTo(0));
            Assert.That(library.TryRemove(action.ActionId, false, out string reason), Is.False);
            Assert.That(reason, Is.EqualTo("studio_action_not_registered"));
        }
    }
}
