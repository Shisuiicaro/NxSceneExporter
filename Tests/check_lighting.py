import sys
from collections import defaultdict

import UnityPy
from UnityPy.enums.ShaderGpuProgramType import ShaderGpuProgramType as GPU


def check(path):
    checked = 0
    failures = []
    for obj in UnityPy.load(path).objects:
        if obj.type.name != "Shader":
            continue
        shader = obj.read_typetree()["m_ParsedForm"]
        names = shader["m_KeywordNames"]
        for subshader in shader["m_SubShaders"]:
            for shader_pass in subshader["m_Passes"]:
                if shader_pass["m_State"]["m_Name"] not in ("ForwardLit", "Universal Forward"):
                    continue
                for stage in ("progVertex", "progFragment"):
                    variants = defaultdict(list)
                    for tier in shader_pass[stage]["m_PlayerSubPrograms"]:
                        for program in tier:
                            variants[program["m_GpuProgramType"]].append({names[i] for i in program["m_KeywordIndices"]})
                    for api, sets in variants.items():
                        if api not in (GPU.kShaderGpuProgramDX11PixelSM40, GPU.kShaderGpuProgramDX11PixelSM50, GPU.kShaderGpuProgramSPIRV):
                            continue
                        available = set.union(*sets)
                        required = {"_ADDITIONAL_LIGHTS", "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT"}
                        if "_ADDITIONAL_LIGHTS" not in available and shader["m_Name"] not in ("Universal Render Pipeline/Lit", "Universal Render Pipeline/Nature/SpeedTree8_PBRLit"):
                            continue
                        checked += 1
                        if not any(required <= keys and not any(k.startswith(("_DBUFFER_", "_REFLECTION_PROBE_")) for k in keys) for keys in sets):
                            failures.append(shader["m_Name"])
    print(path, checked, "forward programs checked", "missing", failures)
    return checked > 0 and not failures


if len(sys.argv) < 2:
    sys.exit("Pass Windows and Linux bundle paths")
sys.exit(not all([check(path) for path in sys.argv[1:]]))
