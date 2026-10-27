# -*- coding: utf-8 -*-
"""Generate QualityManager Luban Excel sources and register tables/enums."""

from __future__ import annotations

from pathlib import Path

import openpyxl

DATA_DIR = Path(r"D:\Fork\trunk\client\Tables\Excel\Data")


def write_sheet(path: Path, rows: list[tuple]) -> None:
    wb = openpyxl.Workbook()
    ws = wb.active
    for row in rows:
        ws.append(list(row))
    wb.save(path)


def append_table_row(ws, full_name: str, value_type: str, input_file: str, index: str, mode: str, comment: str) -> None:
    index_value = index if mode != "one" else None
    ws.append([None, full_name, value_type, True, input_file, index_value, mode, None, comment, None, None])


def main() -> None:
    write_sheet(
        DATA_DIR / "quality_global.xlsx",
        [
            ("##var", "id", "auto_quality_default", "default_target_fps", "mobile_max_tier", "enable_gpu_whitelist", "apply_expensive_changes"),
            ("##type", "int", "bool", "int", "int", "bool", "bool"),
            ("##group", "c", "c", "c", "c", "c", "c"),
            ("##", "id", "首启自动分档", "默认帧率", "移动端最高档", "启用GPU白名单", "切档applyExpensive"),
            (None, 1, True, 60, 4, True, True),
        ],
    )

    tier_rows = [
        ("##var", "id", "name", "unity_quality_index", "target_fps", "render_scale", "shadow_distance", "msaa", "lod_bias",
         "maximum_lod_level", "global_texture_mipmap_limit", "particle_raycast_budget", "v_sync_count"),
        ("##type", "int", "string", "int", "int", "float", "float", "int", "float", "int", "int", "int", "int"),
        ("##group", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c"),
        ("##", "id", "名称", "Unity档", "帧率", "渲染比例", "阴影距离", "MSAA", "LOD Bias", "Max LOD", "纹理Mip", "粒子预算", "VSync"),
    ]
    tier_data = [
        (0, "Very Low", 0, 30, 0.60, 15, 1, 0.3, 0, 1, 4, 0),
        (1, "Low", 1, 30, 0.70, 20, 1, 0.4, 0, 0, 16, 0),
        (2, "Medium", 2, 45, 0.85, 25, 1, 0.7, 0, 0, 64, 1),
        (3, "High", 3, 60, 0.90, 40, 1, 1.0, 0, 0, 256, 1),
        (4, "Very High", 4, 60, 1.00, 70, 2, 1.5, 0, 0, 1024, 1),
        (5, "Ultra", 5, 60, 1.00, 120, 2, 2.0, 0, 0, 4096, 1),
    ]
    for row in tier_data:
        tier_rows.append((None, *row))
    write_sheet(DATA_DIR / "quality_tier.xlsx", tier_rows)

    gpu_rows = [
        ("##var", "id", "priority", "match_type", "match_pattern", "vendor", "tier_offset", "tier_cap", "tier_floor", "force_tier", "comment"),
        ("##type", "int", "int", "QualityGpuMatchType", "string", "QualityGpuVendor", "int", "int", "int", "int", "string"),
        ("##group", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c"),
        ("##", "id", "优先级", "匹配类型", "匹配Pattern", "厂商", "档位偏移", "上限", "下限", "强制档", "备注"),
    ]
    gpu_data = [
        (1, 100, "Contains", "adreno (tm) 6", "Adreno", 0, 4, -1, -1, "骁龙8系"),
        (2, 90, "Contains", "adreno (tm) 5", "Adreno", -1, 3, -1, -1, "骁龙6/7系"),
        (3, 100, "Contains", "mali-g7", "Mali", 0, 4, -1, -1, "高端Mali"),
        (4, 90, "Contains", "mali-g5", "Mali", -1, 2, -1, -1, "中低端Mali"),
        (5, 100, "Contains", "apple a1", "Apple", 0, 4, -1, -1, "iPhone 13+级"),
        (6, 80, "Contains", "apple a", "Apple", -1, 3, -1, -1, "较老iPhone"),
        (7, 100, "Contains", "rtx 40", "NVIDIA", 1, 5, -1, -1, "RTX 40系"),
        (8, 90, "Contains", "rtx 30", "NVIDIA", 0, 5, -1, -1, "RTX 30系"),
        (9, 80, "Contains", "gtx 10", "NVIDIA", -1, 4, -1, -1, "GTX 10系"),
        (10, 70, "Contains", "intel", "Intel", -1, 2, -1, -1, "核显/Intel"),
        (11, 100, "StartsWith", "apple m", "Apple", 1, 5, -1, -1, "Apple Silicon Mac"),
        (12, 90, "Contains", "radeon rx 6", "AMD", 0, 5, -1, -1, "AMD RX 6000"),
    ]
    for row in gpu_data:
        gpu_rows.append((None, *row))
    write_sheet(DATA_DIR / "gpu_profile.xlsx", gpu_rows)

    enums_path = DATA_DIR / "__enums__.xlsx"
    wb = openpyxl.load_workbook(enums_path)
    ws = wb.active
    enum_defs = [
        ("QualityGpuMatchType", False, True, None, "GPU匹配类型", None, "Contains", None, 0, "包含", None),
        (None, None, None, None, None, None, "StartsWith", None, 1, "前缀", None),
        (None, None, None, None, None, None, "Regex", None, 2, "正则", None),
        ("QualityGpuVendor", False, True, None, "GPU厂商", None, "Other", None, 0, "其他", None),
        (None, None, None, None, None, None, "Adreno", None, 1, "Adreno", None),
        (None, None, None, None, None, None, "Mali", None, 2, "Mali", None),
        (None, None, None, None, None, None, "Apple", None, 3, "Apple", None),
        (None, None, None, None, None, None, "NVIDIA", None, 4, "NVIDIA", None),
        (None, None, None, None, None, None, "AMD", None, 5, "AMD", None),
        (None, None, None, None, None, None, "Intel", None, 6, "Intel", None),
    ]
    for row in enum_defs:
        ws.append(list(row))
    wb.save(enums_path)

    tables_path = DATA_DIR / "__tables__.xlsx"
    wb = openpyxl.load_workbook(tables_path)
    ws = wb.active
    append_table_row(ws, "TbQualityGlobal", "QualityGlobal", "quality_global.xlsx", "", "one", "画质全局配置")
    append_table_row(ws, "TbQualityTier", "QualityTierConfig", "quality_tier.xlsx", "id", "map", "画质档位配置")
    append_table_row(ws, "TbGpuProfile", "GpuProfile", "gpu_profile.xlsx", "id", "map", "GPU白名单")
    wb.save(tables_path)

    print("Quality Luban Excel files generated.")


if __name__ == "__main__":
    main()
