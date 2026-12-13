using QuickLook.Common.Plugin;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace QuickLook.Plugin.PrivacyMode;

/// <summary>
/// Picks the viewer QuickLook would have used if this plugin had not claimed the file.
/// The host reopens a preview only by assembly name, and a fresh match would select
/// this plugin again, so the walk is repeated here with this plugin left out.
/// </summary>
static class ViewerChoice
{
    internal readonly struct Candidate
    {
        public Candidate(string assemblyName, int priority, Func<string, bool> canHandle)
        {
            AssemblyName = assemblyName;
            Priority = priority;
            CanHandle = canHandle;
        }

        public string AssemblyName { get; }

        public int Priority { get; }

        public Func<string, bool> CanHandle { get; }
    }

    public static string Choose(string path, IEnumerable<Candidate> candidates)
    {
        if (string.IsNullOrEmpty(path) || candidates == null)
            return null;

        var self = typeof(ViewerChoice).Assembly.GetName().Name;

        foreach (var candidate in candidates.OrderByDescending(candidate => candidate.Priority))
        {
            if (candidate.CanHandle == null || string.IsNullOrEmpty(candidate.AssemblyName))
                continue;

            if (string.Equals(candidate.AssemblyName, self, StringComparison.Ordinal))
                continue;

            bool can;
            try
            {
                can = candidate.CanHandle(path);
            }
            catch (Exception)
            {
                can = false;
            }

            if (can)
                return candidate.AssemblyName;
        }

        return null;
    }

    public static string ChooseFromHost(string path)
    {
        try
        {
            var candidates = ReadHostCandidates();
            if (candidates == null)
                return null;

            return Choose(path, candidates);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static List<Candidate> ReadHostCandidates()
    {
        var managerType = FindPluginManagerType();
        if (managerType == null)
            return null;

        var getInstance = managerType.GetMethod(
            "GetInstance",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var manager = getInstance?.Invoke(null, null);
        if (manager == null)
            return null;

        var pluginsProperty = managerType.GetProperty(
            "LoadedPlugins",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (pluginsProperty?.GetValue(manager) is not IEnumerable plugins)
            return null;

        var candidates = new List<Candidate>();
        foreach (var plugin in plugins)
        {
            if (plugin is not IViewer viewer)
                continue;

            int priority;
            try
            {
                priority = viewer.Priority;
            }
            catch (Exception)
            {
                continue;
            }

            candidates.Add(new Candidate(
                viewer.GetType().Assembly.GetName().Name,
                priority,
                viewer.CanHandle));
        }

        return candidates;
    }

    private static Type FindPluginManagerType()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type found;
            try
            {
                found = assembly.GetType("QuickLook.PluginManager", throwOnError: false);
            }
            catch (Exception)
            {
                continue;
            }

            if (found != null)
                return found;
        }

        return null;
    }
}
