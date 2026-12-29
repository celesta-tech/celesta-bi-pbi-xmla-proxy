import unittest
import xml.etree.ElementTree as ElementTree

from check_coverage import count_missed_branches, problems, total


class CheckCoverage(unittest.TestCase):
    def test_total_counts_lines_and_branches_together(self):
        report = ElementTree.fromstring(
            '<coverage lines-covered="90" lines-valid="100" branches-covered="5" branches-valid="100"/>'
        )
        self.assertEqual(47.5, total(report))

    def test_passes_at_the_minimum_and_refuses_just_under_it(self):
        self.assertEqual([], list(problems(98, 98, 98)))
        self.assertEqual(1, len(list(problems(97.99, 98, 98))))

    def test_refuses_a_minimum_lower_than_masters(self):
        self.assertEqual(1, len(list(problems(99, 97, 98))))
        self.assertEqual([], list(problems(99, 99, 98)))
        self.assertEqual([], list(problems(99, 98, None)))

    def test_a_line_with_a_branch_not_taken_is_not_covered(self):
        report = ElementTree.fromstring(
            '<lines><line number="1" hits="3"/><line number="2" hits="3" condition-coverage="50% (1/2)"/>'
            '<line number="3" hits="3" condition-coverage="100% (2/2)"/></lines>'
        )
        count_missed_branches(report)
        self.assertEqual(["3", "0", "3"], [line.get("hits") for line in report])


if __name__ == "__main__":
    unittest.main()
