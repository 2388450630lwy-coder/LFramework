import copy
import io
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET
import zipfile


ROOT = Path(__file__).resolve().parents[3]
DATA = ROOT / "client/Assets/GameRes/Table"
VALIDATOR = Path(__file__).with_name("ValidateBasicTables.cs")
TABLES = ("tbitem", "tbreward", "tbtask", "tbtaskobjective", "tbactivity", "tbactivitytask",
          "tbavatar", "tbavatarframe", "tbglobaldata")


class BasicTableValidationTests(unittest.TestCase):
    def setUp(self):
        self.rows = {name: json.loads((DATA / f"{name}.json").read_text(encoding="utf-8-sig"))
                     for name in TABLES}

    def validate(self, expected_error=None):
        with tempfile.TemporaryDirectory(prefix="basic-table-check-") as directory:
            for name, rows in self.rows.items():
                Path(directory, f"{name}.json").write_text(json.dumps(rows), encoding="utf-8")
            result = subprocess.run(["dotnet", "run", "--file", str(VALIDATOR), "--", directory],
                                    capture_output=True, text=True, encoding="utf-8")
        if expected_error is None:
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        else:
            self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
            self.assertIn(expected_error, result.stderr)

    def test_valid_exports(self):
        self.validate()

    def test_empty_reward(self):
        self.rows["tbreward"][0]["Items"] = []
        self.validate("奖励列表不能为空")

    def test_missing_objective_target(self):
        self.rows["tbtaskobjective"][0]["TargetId"] = 999999
        self.validate("不匹配")

    def test_task_without_objectives(self):
        task_id = self.rows["tbtask"][0]["Id"]
        self.rows["tbtaskobjective"] = [row for row in self.rows["tbtaskobjective"] if row["TaskId"] != task_id]
        self.validate("至少需要一个任务目标")

    def test_prerequisite_cycle(self):
        first, second = self.rows["tbtask"][:2]
        first["PreTaskIds"] = [second["Id"]]
        second["PreTaskIds"] = [first["Id"]]
        self.validate("循环依赖")

    def test_invalid_activity_window(self):
        activity = self.rows["tbactivity"][0]
        activity["EndTime"] = activity["StartTime"]
        self.validate("结束时间必须晚于开始时间")

    def test_duplicate_activity_binding(self):
        duplicate = copy.deepcopy(self.rows["tbactivitytask"][0])
        duplicate["Id"] = 999999
        self.rows["tbactivitytask"].append(duplicate)
        self.validate("重复绑定")

    def validate_luban_cell(self, workbook_name, cell_address, value, should_fail=True):
        with tempfile.TemporaryDirectory(prefix="luban-invalid-table-") as directory:
            directory = Path(directory)
            shutil.copytree(ROOT / "Tables/Excel/Data", directory / "Data")
            workbook = directory / "Data" / workbook_name
            with zipfile.ZipFile(workbook) as archive:
                files = {name: archive.read(name) for name in archive.namelist()}
            namespace = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
            sheet = ET.fromstring(files["xl/worksheets/sheet1.xml"])
            cell = sheet.find(f".//{namespace}c[@r='{cell_address}']")
            for child in list(cell):
                cell.remove(child)
            cell.set("t", "inlineStr")
            ET.SubElement(ET.SubElement(cell, namespace + "is"), namespace + "t").text = str(value)
            files["xl/worksheets/sheet1.xml"] = ET.tostring(sheet, encoding="utf-8", xml_declaration=True)
            with zipfile.ZipFile(workbook, "w", zipfile.ZIP_DEFLATED) as archive:
                for name, content in files.items():
                    archive.writestr(name, content)
            config = json.loads((ROOT / "Tables/Excel/luban.conf").read_text(encoding="utf-8"))
            config["schemaFiles"][0]["fileName"] = str(ROOT / "Tables/Excel/Defines")
            config_path = directory / "luban.conf"
            config_path.write_text(json.dumps(config), encoding="utf-8")
            result = subprocess.run(["dotnet", str(ROOT / "Tables/Tools/Luban/Luban.dll"), "-t", "client",
                                     "-d", "json", "--conf", str(config_path), "--validationFailAsError",
                                     "-x", f"outputDataDir={directory / 'Output'}"],
                                    capture_output=True, text=True, encoding="utf-8")
            if should_fail:
                self.assertNotEqual(result.returncode, 0, result.stdout + result.stderr)
            else:
                self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_luban_accepts_valid_workbook_copy(self):
        self.validate_luban_cell("Reward.xlsx", "D5", "1002,100", should_fail=False)

    def test_luban_rejects_missing_item_reference(self):
        self.validate_luban_cell("Reward.xlsx", "D5", "999999,1")

    def test_luban_rejects_zero_reward_count(self):
        self.validate_luban_cell("Reward.xlsx", "D5", "1002,0")

    def test_luban_rejects_duplicate_item_id(self):
        self.validate_luban_cell("Item.xlsx", "B6", 1001)

    def test_luban_rejects_missing_localization_key(self):
        self.validate_luban_cell("Item.xlsx", "D5", "item.missing.name")

    def test_luban_rejects_duplicate_localization_key(self):
        self.validate_luban_cell("Localization.xlsx", "B6", "ui.common.confirm")

    def test_luban_accepts_localization_without_id(self):
        rows = json.loads((DATA / "tblocalization.json").read_text(encoding="utf-8-sig"))
        self.assertTrue(rows)
        self.assertTrue(all(isinstance(row.get("Key"), str) and "Id" not in row for row in rows))
        self.validate_luban_cell("Localization.xlsx", "B5", "ui.common.confirm", should_fail=False)

    def test_luban_server_omits_localization(self):
        with tempfile.TemporaryDirectory(prefix="luban-server-tables-") as directory:
            directory = Path(directory)
            code = directory / "Code"
            data = directory / "Data"
            result = subprocess.run(["dotnet", str(ROOT / "Tables/Tools/Luban/Luban.dll"), "-t", "server",
                                     "-c", "cs-dotnet-json", "-d", "json",
                                     "--conf", str(ROOT / "Tables/Excel/luban.conf"), "--validationFailAsError",
                                     "-x", f"outputCodeDir={code}", "-x", f"outputDataDir={data}"],
                                    capture_output=True, text=True, encoding="utf-8")
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertTrue((data / "tbitem.json").exists())
            self.assertFalse((data / "tblocalization.json").exists())
            self.assertFalse((code / "Localization.cs").exists())
            self.assertFalse((code / "TbLocalization.cs").exists())
            self.assertNotIn("TbLocalization", (code / "Tables.cs").read_text(encoding="utf-8-sig"))

    def test_workbook_compatibility_namespaces_are_declared(self):
        compatibility = "{http://schemas.openxmlformats.org/markup-compatibility/2006}Ignorable"
        for workbook in (ROOT / "Tables/Excel/Data").glob("*.xlsx"):
            if workbook.name.startswith("~$"):
                continue
            with zipfile.ZipFile(workbook) as archive:
                for name in archive.namelist():
                    if not name.startswith("xl/worksheets/") or not name.endswith(".xml"):
                        continue
                    with self.subTest(workbook=workbook.name, part=name):
                        prefixes = set()
                        for event, value in ET.iterparse(io.BytesIO(archive.read(name)), events=("start-ns", "start")):
                            if event == "start-ns":
                                prefixes.add(value[0])
                            else:
                                self.assertTrue(set(value.get(compatibility, "").split()).issubset(prefixes),
                                                "Excel compatibility prefixes must be declared on the worksheet")
                                break


if __name__ == "__main__":
    unittest.main()
