"""Exercise the disposable IntegrationTest stack using real cookies."""
import json
from urllib.request import build_opener, HTTPCookieProcessor, Request
from urllib.error import HTTPError

def client(subject):
    opener = build_opener(HTTPCookieProcessor())
    def call(path, data=None, status=200):
        request = Request("http://127.0.0.1:8080/" + path,
                          None if data is None else json.dumps(data).encode(),
                          {"Content-Type": "application/json", "X-Work": "1"})
        try:
            response = opener.open(request, timeout=10)
        except HTTPError as error:
            response = error
        body = response.read()
        assert response.code == status, (path, response.code, status, body[:300])
        if body and status == 200:
            return json.loads(body)
    if subject:
        call("test/" + subject, {})
    return call

client(None)("api/work", status=401)
lead, dev, reader, other = map(client, ["lead","developer","reader","outside"])
work = lead("api/work")
a, b = [t["id"] for t in work["teams"]]
def developer(team):
    return next(m["id"] for m in work["members"] if m["teamId"] == team and m["name"] == "developer")
product = lead("api/areas", dict(name="Pilot", kind="Product", teams=[a,b]))
project = lead("api/areas", dict(name="Release", kind="Project", teams=[a], productId=product["id"]))
lead("api/areas", dict(name="Independent", kind="Project", teams=[b]))
item = dict(areaId=project["id"], teamId=a, title="Fix search", description="Search by key",
            priority="High", kind="Bug", status="Backlog", assignee=developer(a))
lead("api/tickets", dict(item, assignee=developer(b)), 400)
reader("api/tickets", item, 403)
ticket = lead("api/tickets", item)
history = "api/tickets/" + ticket["id"] + "/history"
assert not other("api/work")["tickets"]
other(history, status=404)
other("api/tickets", ticket, 403)
assert dev("api/work")["tickets"] == [ticket]
updated = dev("api/tickets", dict(ticket, status="To Do"))
dev("api/tickets", ticket, 409)
assert [x["revision"] for x in lead(history)] == [1,2]
lead("api/areas/" + project["id"] + "/archive", {}, 204)
lead("api/tickets", updated, 409)
assert len(lead(history)) == 2

new_team = lead("api/teams", dict(name="Support", workspace=work["teams"][0]["workspace"]))
member = dict(teamId=new_team["id"], name="Reviewer", subject="reviewer", role="Viewer")
lead("api/members", member)
lead("api/members", member, 409)
assert len(client("reviewer")("api/work")["teams"]) == 1
dev("api/members", dict(member, teamId=a), 403)
