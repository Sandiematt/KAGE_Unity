using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A weapon's feel report, its feet, its trait checks and its pictures in one start of Unity, so that whoever waits for a turn waits once.
    /// <code>py Tools/kage_unity.py all -executeMethod Kage.Tests.OneStart.CommandLine -weapon kannuki -into Logs/kannuki -what strips,hits -out D:/pictures</code>
    /// <c>-into</c> is the folder for feel.txt, feet.txt and tricks.txt; what follows goes to the gallery (<see cref="KageGallery"/>) as it stands. It is run last and ends Unity.
    /// Each job may still be started alone, as before.
    /// </summary>
    public static class OneStart
    {
        static bool _more;
        static int _worst;
        /// <summary>Where the feet report goes in this start; null when it was started alone.</summary>
        internal static string Feet { get; private set; }

        public static void CommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-into");
            string into = at >= 0 && at + 1 < args.Length ? args[at + 1] : "Logs";
            Directory.CreateDirectory(into);
            _worst = 0;
            _more = true;
            Job(WeaponFeelReport.CommandLine, "Logs/feel.txt", into + "/feel.txt");
            Feet = into + "/feet.txt";
            Job(WeaponFeetReport.CommandLine, Feet, Feet);
            Job(WeaponTrickCheck.CommandLine, "Logs/tricks.txt", into + "/tricks.txt");
            _more = false;
            KageGallery.CommandLine();
        }

        static void Job(Action job, string wrote, string to)
        {
            try { job(); }
            catch (Exception e) { _worst = 1; Debug.LogException(e); }
            if (wrote == to || !File.Exists(wrote)) return;
            if (File.Exists(to)) File.Delete(to);
            File.Move(wrote, to);
        }

        /// <summary>A job is done: it ends Unity, unless another one waits its turn in this start.</summary>
        internal static void End(int code)
        {
            _worst = Mathf.Max(_worst, code);
            if (!_more) EditorApplication.Exit(_worst);
        }
    }
}
