"""Simulate adding a pending entry without changing the Unity project."""
import io
from contextlib import redirect_stdout
import json
from pathlib import Path
import runpy
import sys
import tempfile
import unittest
from unittest.mock import patch

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))
import spell_catalog as catalog

draft = runpy.run_path(str(TOOLS / 'draft-spell.py'))['draft']


class CatalogChecks(unittest.TestCase):
    def setUp(self):
        self.data = json.loads(catalog.read(catalog.RUNTIME))

    def test_draft_and_sync(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            for src in (catalog.README, catalog.GUIDE, catalog.RUNTIME, catalog.MIRROR,
                        catalog.SCRIPTS / 'SpellLibrary.cs', catalog.SCRIPTS / 'DirectSpell.cs'):
                (root / src.name).write_bytes(src.read_bytes())
            with patch.multiple(catalog, ROOT=root, SCRIPTS=root, RUNTIME=root / catalog.RUNTIME.name,
                                MIRROR=root / catalog.MIRROR.name, GUIDE=root / catalog.GUIDE.name,
                                README=root / catalog.README.name):
                # Generate the pending case in the fixture so the test also runs with a full catalog.
                definitions = root / 'DirectSpell.cs'
                key = 'True Polymorph'
                lines = catalog.read(definitions).splitlines(keepends=True)
                definitions.write_text(''.join(line for line in lines if f'new DirectSpell("{key}"' not in line),
                                       encoding='utf-8')
                with redirect_stdout(io.StringIO()):
                    catalog.sync(self.data, write=True)
                before = catalog.sync(self.data)
                entry = next(s for s in self.data['spells'] if s['name'] == key)
                self.assertEqual(entry['implementation'], catalog.PENDING)
                text = draft(entry, point=True)
                self.assertIn('SelectedSpellPoint', text)
                self.assertIn(f'{entry["level"]}, 30, 0', text)
                self.assertIn('TODO_EFFECT', text)
                self.assertEqual(entry['implementation'], catalog.PENDING)
                source = catalog.read(definitions).replace('Available={', 'Available={\n' + text.splitlines()[1])
                definitions.write_text(source, encoding='utf-8')
                with self.assertRaisesRegex(ValueError, 'Incomplete spell draft'):
                    catalog.sync(self.data, write=True)
                definitions.write_text(source.replace('TODO_EFFECT', 'fixture'), encoding='utf-8')
                with self.assertRaisesRegex(ValueError, 'Stale spell data'):
                    catalog.sync(self.data)
                self.assertEqual(json.loads(catalog.read(catalog.RUNTIME))['spells'],
                                 json.loads(catalog.read(catalog.MIRROR))['spells'])
                with redirect_stdout(io.StringIO()):
                    after = catalog.sync(self.data, write=True)
                self.assertEqual(after[catalog.COMBAT], before[catalog.COMBAT] + 1)
                self.assertEqual(after[catalog.PENDING], before[catalog.PENDING] - 1)
                self.assertEqual(catalog.sync(json.loads(catalog.read(catalog.RUNTIME))), after)

    def test_reject_inconsistent_input(self):
        record = next(s for s in self.data['spells'] if s['name'] == 'Heal')
        with self.assertRaises(ValueError):
            draft(record)
        for field, value in [('level', -1), ('classes', ['Artificer']), ('components', ['M']),
                             ('castingTime', '仪式'), ('name', 'Acid Splash')]:
            with self.subTest(field=field), patch.dict(record, {field: value}):
                with self.assertRaises(ValueError):
                    catalog.inventory(self.data)


if __name__ == '__main__':
    unittest.main()
