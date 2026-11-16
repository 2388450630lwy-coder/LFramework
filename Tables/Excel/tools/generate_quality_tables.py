# -*- coding: utf-8 -*-
"""Generate QualityManager Luban Excel sources and register tables/enums."""

from __future__ import annotations

from copy import copy
from pathlib import Path

import openpyxl
from openpyxl.styles import PatternFill

DATA_DIR = Path(__file__).resolve().parents[1] / "Data"


def format_sheet(ws) -> None:
    header_rows = 0
    while isinstance(ws.cell(header_rows + 1, 1).value, str) and ws.cell(header_rows + 1, 1).value.startswith("##"):
        header_rows += 1
    header_fill = PatternFill(fill_type="solid", fgColor="FF5B9BD5")
    for row in ws.iter_rows():
        for cell in row:
            font = copy(cell.font)
            font.name = "DengXian"
            font.scheme = None
            cell.font = font
            cell.fill = header_fill if cell.row <= header_rows else PatternFill()
        if row[0].row <= header_rows:
            ws.row_dimensions[row[0].row].fill = header_fill
            ws.row_dimensions[row[0].row].font = copy(row[0].font)


def write_sheet(path: Path, rows: list[tuple]) -> None:
    wb = openpyxl.Workbook()
    ws = wb.active
    for row in rows:
        ws.append(list(row))
    format_sheet(ws)
    wb.save(path)


def append_table_row(ws, full_name: str, value_type: str, input_file: str, index: str, mode: str, comment: str) -> None:
    index_value = index if mode != "one" else None
    ws.append([None, full_name, value_type, True, input_file, index_value, mode, None, comment, None, None])


def main() -> None:
    tier_rows = [
        ("##var", "Id", "Tier", "Name", "UnityQualityIndex", "TargetFps", "RenderScale", "ShadowDistance", "Msaa", "LodBias",
         "MaximumLodLevel", "GlobalTextureMipmapLimit", "ParticleRaycastBudget", "VSyncCount"),
        ("##type", "int", "int", "string", "int", "int", "float", "float", "int", "float", "int", "int", "int", "int"),
        ("##group", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c"),
        ("##", "Id", "画质档位（保留0至5）", "名称", "引擎画质索引", "目标帧率", "渲染比例", "阴影距离", "抗锯齿采样数", "细节层级偏移", "最大细节层级", "全局纹理多级渐远限制", "粒子射线检测预算", "垂直同步次数"),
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
        tier_rows.append((None, row[0] + 1001, *row))
    write_sheet(DATA_DIR / "QualityTier.xlsx", tier_rows)

    gpu_rows = [
        ("##var", "Id", "Priority", "MatchType", "MatchPattern", "Vendor", "TierOffset", "TierCap", "TierFloor", "ForceTier", "Comment"),
        ("##type", "int", "int", "QualityGpuMatchType", "string", "QualityGpuVendor", "int", "int", "int", "int", "string"),
        ("##group", "c", "c", "c", "c", "c", "c", "c", "c", "c", "c"),
        ("##", "Id", "优先级", "匹配类型", "匹配模式", "显卡厂商", "档位偏移", "档位上限", "档位下限", "强制档位", "备注"),
    ]
    gpu_data = [
        (1001, 100, "Contains", "adreno (tm) 6", "Adreno", 0, 4, -1, -1, "骁龙8系"),
        (1002, 90, "Contains", "adreno (tm) 5", "Adreno", -1, 3, -1, -1, "骁龙6/7系"),
        (2001, 100, "Contains", "mali-g7", "Mali", 0, 4, -1, -1, "高端Mali"),
        (2002, 90, "Contains", "mali-g5", "Mali", -1, 2, -1, -1, "中低端Mali"),
        (3001, 100, "Contains", "apple a1", "Apple", 0, 4, -1, -1, "iPhone 13+级"),
        (3002, 80, "Contains", "apple a", "Apple", -1, 3, -1, -1, "较老iPhone"),
        (4001, 100, "Contains", "rtx 40", "NVIDIA", 1, 5, -1, -1, "RTX 40系"),
        (4002, 90, "Contains", "rtx 30", "NVIDIA", 0, 5, -1, -1, "RTX 30系"),
        (4003, 80, "Contains", "gtx 10", "NVIDIA", -1, 4, -1, -1, "GTX 10系"),
        (6001, 70, "Contains", "intel", "Intel", -1, 2, -1, -1, "核显/Intel"),
        (3003, 100, "StartsWith", "apple m", "Apple", 1, 5, -1, -1, "Apple Silicon Mac"),
        (5001, 90, "Contains", "radeon rx 6", "AMD", 0, 5, -1, -1, "AMD RX 6000"),
    ]
    for row in sorted(gpu_data, key=lambda row: row[0]):
        gpu_rows.append((None, *row))
    write_sheet(DATA_DIR / "GpuProfile.xlsx", gpu_rows)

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
    if not any(row[1].value == "QualityGpuMatchType" for row in ws):
        for row in enum_defs:
            ws.append([None, *row])
    format_sheet(ws)
    wb.save(enums_path)

    tables_path = DATA_DIR / "__tables__.xlsx"
    wb = openpyxl.load_workbook(tables_path)
    ws = wb.active
    if not any(row[1].value == "TbQualityTier" for row in ws):
        append_table_row(ws, "TbQualityTier", "QualityTierConfig", "QualityTier.xlsx", "Id", "map", "画质档位配置")
    if not any(row[1].value == "TbGpuProfile" for row in ws):
        append_table_row(ws, "TbGpuProfile", "GpuProfile", "GpuProfile.xlsx", "Id", "map", "GPU白名单")
    format_sheet(ws)
    wb.save(tables_path)

    print("Quality Luban Excel files generated.")


if __name__ == "__main__":
    main()
