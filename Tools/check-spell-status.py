"""Check by default. Only --sync updates the inventory, counts and level index."""
import argparse
import json
from spell_catalog import RUNTIME, read, sync


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--sync', action='store_true', help='write generated files')
    args = parser.parse_args()
    try:
        counts = sync(json.loads(read(RUNTIME)), args.sync)
    except (ValueError, KeyError, OSError) as error:
        parser.error(str(error))
    print('PASS: spell definitions, levels, components, inventories and documentation', dict(counts))


if __name__ == '__main__':
    main()
