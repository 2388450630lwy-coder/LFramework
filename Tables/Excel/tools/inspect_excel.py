import openpyxl
from pathlib import Path

base = Path(r"D:\Fork\trunk\client\Tables\Excel\Data")
for name in ["__tables__.xlsx", "__enums__.xlsx", "__beans__.xlsx", "item.xlsx"]:
    p = base / name
    wb = openpyxl.load_workbook(p, read_only=True, data_only=True)
    ws = wb.active
    print("===", name, "===")
    for row in ws.iter_rows(max_row=10, values_only=True):
        print(row)
    wb.close()
