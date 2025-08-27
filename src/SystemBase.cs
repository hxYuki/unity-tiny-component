using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Ett
{
    [AttributeUsage(AttributeTargets.Method)]
    public class SystemAttribute : Attribute
    {
        public SystemSchedule schedule;

        public SystemAttribute(SystemSchedule schedule)
        {
            this.schedule = schedule;
        }
    }
    [AttributeUsage(AttributeTargets.Method)]
    public class BeforeAttribute : Attribute
    {
        public string[] System { get; set; }

        public BeforeAttribute(params string[] systemName)
        {
            System = systemName;
        }
    }
    [AttributeUsage(AttributeTargets.Method)]
    public class AfterAttribute : Attribute
    {
        public string[] System { get; set; }

        public AfterAttribute(params string[] systemName)
        {
            System = systemName;
        }
    }

    public enum SystemSchedule
    {
        FixedUpdate, Update, Start
    }

    public interface ISystem;

    public class SystemBase<T> : ISystem where T : SystemBase<T>, new()
    {
        protected EntityBase entity = null;

        protected SystemBase() { }


        
        public static T Inject(EntityBase entity, List<Action>? updateActions, List<Action>? fixedUpdateActions,
            List<Action>? startActions)
        {
            var s = new T();
            s.entity = entity;
            var nodes = typeof(T).GetMethods(System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Where(m => m.GetCustomAttributes(typeof(SystemAttribute), false).Length > 0)
                    .Select(m =>
                    {
                        return new Graph.GraphNode<MethodInfo>(m);
                    });
            List<Graph.GraphNode<MethodInfo>> updateNodes = [];
            List<Graph.GraphNode<MethodInfo>> fixedUpdateNodes = [];
            List<Graph.GraphNode<MethodInfo>> startNodes = [];

            foreach (var node in nodes)
            {
                SystemSchedule schedule = node.Value.GetCustomAttribute<SystemAttribute>().schedule;
                if (schedule == SystemSchedule.Update)
                {
                    updateNodes.Add(node);
                }
                else if (schedule == SystemSchedule.FixedUpdate)
                {
                    fixedUpdateNodes.Add(node);
                }
                else if (schedule == SystemSchedule.Start)
                {
                    startNodes.Add(node);
                }
            }

            var updateGraph = BuildGraph(updateNodes);
            var fixedUpdateGraph = BuildGraph(fixedUpdateNodes);
            var startGraph = BuildGraph(startNodes);

            var sortedUpdate = TopologicalSort(updateGraph).Select(n => (Action)n.Value.CreateDelegate(typeof(Action), s));
            var sortedFixedUpdate = TopologicalSort(fixedUpdateGraph).Select(n => (Action)n.Value.CreateDelegate(typeof(Action), s));
            var sortedStart = TopologicalSort(startGraph).Select(n => (Action)n.Value.CreateDelegate(typeof(Action), s));

            // if (updateActions != null)
            // {

            updateActions?.AddRange(sortedUpdate);
            // }
            // if (fixedUpdateActions != null)
            fixedUpdateActions?.AddRange(sortedFixedUpdate);
            // if (startActions != null)
            startActions?.AddRange(sortedStart);
            return s;
        }

        private static List<Graph.GraphNode<MethodInfo>> BuildGraph(List<Graph.GraphNode<MethodInfo>> nodes)
        {
            foreach (var node in nodes)
            {
                var beforeSystems = node.Value.GetCustomAttributes(typeof(BeforeAttribute), false).SelectMany(attr => (attr as BeforeAttribute)?.System).Select(GetNode);
                var afterSystems = node.Value.GetCustomAttributes(typeof(AfterAttribute), false).SelectMany(attr => (attr as AfterAttribute)?.System).Select(GetNode);
                // node.From.AddRange(beforeSystems.Where(n => n != null));
                foreach (var before in beforeSystems)
                {
                    before?.From.Add(node);
                }
                node.From.AddRange(afterSystems.Where(n => n != null));
            }

            return nodes;

            Graph.GraphNode<MethodInfo> GetNode(string methodName)
            {
                return nodes.First(n => n.Value.Name == methodName);
            }
        }

        private static IEnumerable<Graph.GraphNode<MethodInfo>> TopologicalSort(List<Graph.GraphNode<MethodInfo>> root)
        {
            var sorted = new List<Graph.GraphNode<MethodInfo>>();
            var visited = new HashSet<Graph.GraphNode<MethodInfo>>();
            var visiting = new HashSet<Graph.GraphNode<MethodInfo>>(); // 用于检测环

            foreach (var node in root)
            {
                if (!visited.Contains(node))
                {
                    Visit(node);
                }
            }

            return sorted;

            void Visit(Graph.GraphNode<MethodInfo> node)
            {
                if (visited.Contains(node))
                    return;

                if (visiting.Contains(node))
                {
                    throw new InvalidOperationException($"Cycle detected in the graph at node {node.Value.Name}");
                }

                visiting.Add(node);

                foreach (var neighbor in node.From.Distinct())
                {
                    Visit(neighbor);
                }

                visiting.Remove(node);
                visited.Add(node);
                sorted.Add(node);
            }
        }
    }

    public class DemoSystem : SystemBase<DemoSystem>
    {
        [System(SystemSchedule.Update)]
        [Before(nameof(DoAnotherThing))]
        [After(nameof(DoSomethingElse))]
        void DoSomething()
        {

        }
        [System(SystemSchedule.Update)]
        void DoSomethingElse() { }

        [System(SystemSchedule.Update)]
        void DoAnotherThing() { }
    }
}