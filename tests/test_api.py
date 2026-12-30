"""Run against an empty, disposable TeamTaskApi database with the API running."""
import json
import os
import unittest
from urllib.error import HTTPError
from urllib.request import Request, urlopen

BASE_URL = os.environ.get("TEAM_TASK_API_URL", "http://localhost:5257")


def request(method, path, user=1, body=None):
    headers = {"Content-Type": "application/json"}
    if user is not None:
        headers["X-User-Id"] = str(user)
    data = json.dumps(body).encode() if body is not None else None
    try:
        response = urlopen(Request(BASE_URL + path, data=data, headers=headers,
                                   method=method), timeout=10)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        return response.status, json.loads(raw) if raw else None


class TaskRulesTests(unittest.TestCase):
    def setUp(self):
        self.created = []

    def tearDown(self):
        for task_id in self.created:
            request("DELETE", f"/api/tasks/{task_id}")

    def create(self, assignee=2, due="2000-01-01T00:00:00Z"):
        body = {"title": "Integration test", "assigneeId": assignee,
                "priority": "Medium", "dueDate": due}
        status, task = request("POST", "/api/tasks", body=body)
        self.assertEqual(status, 201, task)
        self.created.append(task["id"])
        self.assertEqual(task["status"], "To Do")
        return task["id"]

    def change(self, task_id, status, user=2):
        return request("PATCH", f"/api/tasks/{task_id}/status", user,
                       {"status": status})

    def test_identity_validation(self):
        self.assertEqual(request("GET", "/api/users", None)[0], 401)
        self.assertEqual(request("GET", "/api/users", 99)[0], 401)
        self.assertEqual(request("GET", "/api/users", 2)[0], 200)
        status, error = request("POST", "/api/tasks", body={})
        self.assertEqual(status, 400)
        self.assertTrue(error["message"])

    def test_transition_and_history(self):
        task = self.create()
        self.assertEqual(self.change(task, "Done")[0], 409)
        self.assertEqual(self.change(task, "In Progress", 3)[0], 403)
        self.assertEqual(self.change(task, "In Progress")[0], 200)
        self.assertEqual(self.change(task, "To Do")[0], 409)
        self.assertEqual(self.change(task, "Done", 1)[0], 200)
        status, history = request("GET", f"/api/tasks/{task}/history")
        self.assertEqual(status, 200)
        self.assertEqual([(h["oldStatus"], h["newStatus"], h["changedById"])
                          for h in history],
                         [("To Do", "In Progress", 2), ("In Progress", "Done", 1)])
        self.assertTrue(all(h["changedAt"] for h in history))

    def test_subtask_blocks_completion(self):
        task = self.create()
        code, subtask = request("POST", f"/api/tasks/{task}/subtasks",
                                body={"title": "Test subtask"})
        self.assertEqual(code, 201)
        self.assertEqual(self.change(task, "In Progress")[0], 200)
        self.assertEqual(self.change(task, "Done")[0], 409)
        code, item = request("PATCH", f"/api/tasks/{task}/subtasks/{subtask['id']}/complete")
        self.assertEqual(code, 200)
        self.assertTrue(item["isCompleted"])
        self.assertEqual(self.change(task, "Done")[0], 200)
        self.assertEqual(request("POST", f"/api/tasks/{task}/subtasks",
                                 body={"title": "Late subtask"})[0], 409)

    def test_active_limit_and_reassignment(self):
        for _ in range(3):
            task = self.create()
            self.assertEqual(self.change(task, "In Progress")[0], 200)
        fourth = self.create()
        self.assertEqual(self.change(fourth, "In Progress", 1)[0], 409)
        other = self.create(3)
        self.assertEqual(self.change(other, "In Progress", 3)[0], 200)
        body = {"title": "Transfer test", "assigneeId": 2,
                "priority": "High", "dueDate": "2027-01-15T12:00:00Z"}
        self.assertEqual(request("PUT", f"/api/tasks/{other}", body=body)[0], 409)
        self.assertEqual(request("GET", f"/api/tasks/{other}")[1]["assigneeId"], 3)

    def test_report_and_filters(self):
        open_task = self.create()
        done_task = self.create()
        self.assertEqual(self.change(done_task, "In Progress")[0], 200)
        self.assertEqual(self.change(done_task, "Done")[0], 200)
        code, page = request("GET", "/api/tasks?assigneeId=2&status=To%20Do&page=1&pageSize=1")
        self.assertEqual(code, 200)
        self.assertEqual(page["totalCount"], 1)
        self.assertEqual(page["items"][0]["id"], open_task)
        code, data = request("GET", "/api/reports/workload")
        self.assertEqual(code, 200)
        rows = {r["userId"]: r for r in data}
        self.assertEqual(set(rows), {1, 2, 3, 4})
        self.assertEqual(rows[2]["openTaskCount"], 1)
        self.assertEqual(rows[2]["overdueTaskCount"], 1)
        self.assertGreaterEqual(rows[2]["averageCompletionMinutes"], 0)
        self.assertEqual(rows[4]["openTaskCount"], 0)
        self.assertIsNone(rows[4]["averageCompletionMinutes"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
