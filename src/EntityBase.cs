using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ett
{
    public interface IComponent
    {
        string Show()
        {
            return GetType().Name;
        }
    };

    public interface IStackableComponent : IComponent
    {
        IStackableComponent Stack(IStackableComponent? other)
        {
            return this;
        }
    }


    public partial class EntityBase : MonoBehaviour
    {
        Dictionary<int, IComponent> components = [];
        Dictionary<int, int> stackables = [];

        protected List<Action> fixedUpdateActions = [];
        protected List<Action> updateActions = [];
        protected List<Action> startActions = [];

        Dictionary<int, ISystem> systems = [];

        protected void AddSystem<T>() where T : SystemBase<T>, new()
        {
            var system = SystemBase<T>.Inject(this, updateActions, fixedUpdateActions, startActions);
            systems.Add(SystemID<T>.ID, system);

            startActions.ForEach(action => action.Invoke());
        }
        public T GetSystem<T>() where T : SystemBase<T>, new()
        {
            if (systems.TryGetValue(SystemID<T>.ID, out var system))
            {
                return (T)system;
            }
            throw new InvalidOperationException("System not found: " + SystemID<T>.Type.Name);
        }

        private void Update()
        {

            foreach (var action in updateActions)
            {
                action.Invoke();
            }
        }

        private void FixedUpdate()
        {
            foreach (var action in fixedUpdateActions)
            {
                action.Invoke();
            }
        }


        /// <summary>This will not override existing component data by default.</summary>
        public void Add<T>(T component = default)
            where T : struct, IComponent
        {
            if (component is IStackableComponent stackable)
            {
                if (stackables.TryGetValue(ComponentID<T>.ID, out var count))
                {
                    stackables[ComponentID<T>.ID] = count + 1;
                }
                else
                {
                    stackables.Add(ComponentID<T>.ID, 1);
                }

                if (components.TryGet<T>(ComponentID<T>.ID) is not IStackableComponent c)
                {
                    components[ComponentID<T>.ID] = stackable;
                }
                else
                {
                    components[ComponentID<T>.ID] = c.Stack(stackable);
                }
            }

            components.TryAdd(ComponentID<T>.ID, component);
        }

        /// <summary>
        /// A null component will remove the component of type T.
        /// </summary>
        public void AddOverrideNullable<T>(T? component)
            where T : struct, IComponent
        {
            switch (component)
            {
                case null:
                    Remove<T>();
                    break;
                case { } c:
                    AddOverride(c);
                    break;
            }
        }

        public void AddOverride<T>(T component) where T : struct, IComponent
        {
            if (component is IStackableComponent stackable)
            {
                if (stackables.TryGetValue(ComponentID<T>.ID, out var count))
                {
                    stackables[ComponentID<T>.ID] = count + 1;
                }
                else
                {
                    stackables.Add(ComponentID<T>.ID, 1);
                }


                if (components.TryGet<T>(ComponentID<T>.ID) is not IStackableComponent c)
                {
                    components[ComponentID<T>.ID] = stackable;
                }
                else
                {
                    components[ComponentID<T>.ID] = c.Stack(stackable);
                }
            }
            else
                components[ComponentID<T>.ID] = component;
        }

        public void Remove<T>()
            where T : struct, IComponent
        {
            //if (component == null) throw new ArgumentNullException(nameof(component));
            if (stackables.TryGetValue(ComponentID<T>.ID, out var count) && count > 1)
            {
                stackables[ComponentID<T>.ID] = count - 1;
            }
            else
            {
                stackables[ComponentID<T>.ID] = 0;
            }

            // null replacing the component avoids allocations
            components[ComponentID<T>.ID] = null;
        }

        public bool Has<T>()
            where T : struct, IComponent
        {
            return Try<T>() is not null;
        }

        public T? Try<T>()
            where T : struct, IComponent
        {
            if (components.TryGetValue(ComponentID<T>.ID, out var component) && component != null)
            {
                return (T)component;
            }

            return null;
        }

        public T Get<T>()
            where T : struct, IComponent
        {
            if (components.TryGetValue(ComponentID<T>.ID, out var component) && component != null)
            {
                return (T)component;
            }

            throw new InvalidOperationException("Component not found: " + ComponentID<T>.Type.Name);
        }
    }

    public static class DictExt
    {
        public static T? TryGet<T>(this Dictionary<int, IComponent> dict, int key) where T : struct, IComponent
        {
            if (dict.TryGetValue(key, out IComponent value))
            {
                return (T)value;
            }

            return null;
        }
    }

    class ComponentID<T> where T : struct, IComponent
    {
        public static readonly Type Type = typeof(T);
        public static readonly int ID = Type.GetHashCode();
    }
    class SystemID<T> where T : SystemBase<T>, new()
    {
        public static readonly Type Type = typeof(T);
        public static readonly int ID = Type.GetHashCode();
    }
}