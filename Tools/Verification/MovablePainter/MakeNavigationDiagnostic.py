from pathlib import Path

root = Path(__file__).resolve().parents[3]
source = (root / 'CodeWars2/Assets/Game/Robots/Navigation/Routing/SmoothNavigationPath.cs').read_text(encoding='utf-8-sig')
source = source.replace('public static class SmoothNavigationPath', 'public static class DiagnosticNavigationPath')
source = source.replace('if (!rounded) return false;', 'if (!rounded) throw new System.Exception("Failed bend " + i + ": " + string.Join("; ", System.Array.ConvertAll(corners, p => p.ToString("F4"))));')
checks = (root / 'Tools/Verification/MovablePainter/NavigationChecks.cs').read_text(encoding='utf-8-sig')
checks = checks.replace('using System;', '').replace('using System.Collections.Generic;', '').replace('using UnityEngine;', '').replace('using UnityEngine.AI;', '')
checks = checks.replace('using System.Linq;', '').replace('using UnityEditor;', '').replace('using Sprint2.Robots.Navigation;', '')
source = 'using System;\nusing System.Linq;\nusing UnityEditor;\nusing Sprint2.Robots.Navigation;\n' + source
source += checks.replace('PainterNavigationChecks', 'DiagnosticNavigationChecks').replace('SmoothNavigationPath.Build', 'DiagnosticNavigationPath.Build')
output = root / 'Tools/Verification/MovablePainter/Artifacts/DebugNavigation.cs'
output.write_text(source, encoding='utf-8')
