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
            return body if path.startswith("api/files/") else json.loads(body)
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
import uuid
path = "api/tickets/" + ticket["id"] + "/notes"
note = dict(id=str(uuid.uuid4()), body="Check the fix", mention=developer(a),
            filename="test.txt", data="aGk=")
reader(path, note, 403)
other(path, status=404)
lead(path, dict(note, mention=developer(b)), 400)
lead(path, note, 204)
lead(path, note, 204)
assert len(dev(path)) == 1
assert dev("api/files/" + note["id"]) == b"hi"
other("api/files/" + note["id"], status=404)
# Project pages and replies must stay inside the authorizing team.
page_input=dict(teamId=a,areaId=project["id"],title="Setup",body="**Private**",formatted=True,
                filename="guide.txt",upload="aGk=")
lead("api/knowledge",dict(page_input,filename="../guide.txt"),400)
page_v1=lead("api/knowledge",page_input)
other("api/page-files/"+page_v1["assetId"],status=404)
page=page_v1
for revision in range(2,14):
    page=lead("api/knowledge",dict(page,body="Revision "+str(revision)))
page_history="api/knowledge/"+page["pageId"]+"/history?before="
other(page_history+"13",status=404)
assert [v["revision"] for v in dev(page_history+"13")]==list(range(12,2,-1))
assert [v["revision"] for v in dev(page_history+"3")]==[2,1]
assert [v["revision"] for v in lead("api/work")["pages"] if v["pageId"]==page["pageId"]]==[13]
assert page["assetId"]==page_v1["assetId"]
assert not other("api/work")["pages"]
thread=dict(teamId=a,areaId=project["id"],channel="Review",body="Ready?")
reader("api/discussions",thread,403)
root=lead("api/discussions",thread)
reply=dict(thread,parentId=root["id"],body="Checked")
lead("api/discussions",dict(reply,areaId=product["id"]),400)
other("api/reminders",dict(postId=root["id"],day=work["today"]),404)
assert not other("api/work")["posts"]
mine_a=next(m["id"] for m in work["members"] if m["id"] in work["mine"] and m["teamId"]==a)
dev("api/thread-settings",dict(id=mine_a,mode="Off"),403)
dev("api/discussions",reply)
received=lead("api/work")["notices"]
assert len(received)==1
lead("api/notices/"+received[0]["id"]+"/read",{},204)
lead("api/thread-settings",dict(id=mine_a,mode="Off"),204)
dev("api/discussions",reply)
assert not lead("api/work")["notices"]
lead("api/thread-settings",dict(id=mine_a,mode="Replies"),204)
alerts = dev("api/work")["alerts"]
assert sorted(x["kind"] for x in alerts) == ["Assigned","Mentioned"]
assert not other("api/work")["alerts"]
read = "api/alerts/" + alerts[0]["id"] + "/read"
reader(read, {}, 404)
dev(read, {}, 204)
assert len(dev("api/work")["alerts"]) == 1
dev("api/tickets", dict(updated, status="Done"), 400)
def move(status, **changes):
    global updated
    updated = dev("api/tickets", dict(updated, status=status, **changes))
move("In Progress")
move("In Review")
dev("api/tickets", dict(updated, status="In Progress"), 400)
move("In Progress", reason="Fix missing label")
move("In Review", reason=None)
move("Testing", blocker="Waiting for QA")
assert updated["blockedAt"]
dev("api/tickets", dict(updated, status="Done"), 400)
move("Done", blocker=None)
dev("api/tickets", dict(updated, status="In Progress", reason="Regression"), 400)
policy = dict(id=a, allowReopen=True, allowDirectApproval=False)
dev("api/policy", policy, 403)
lead("api/policy", policy, 204)
move("In Progress", reason="Regression")
lead("api/areas/" + project["id"] + "/archive", {}, 204)
lead("api/tickets", updated, 409)
assert len(lead(history)) == updated["revision"]

new_team = lead("api/teams", dict(name="Support", workspace=work["teams"][0]["workspace"]))
member = dict(teamId=new_team["id"], name="Reviewer", subject="reviewer", role="Viewer")
lead("api/members", member)
lead("api/members", member, 409)
assert len(client("reviewer")("api/work")["teams"]) == 1
dev("api/members", dict(member, teamId=a), 403)

# PM-10. Plan independent of workflow status.
def plan(name, start, end, kind="Sprint"):
    return dict(teamId=a, kind=kind, name=name, start=start, end=end)
first = plan("Pilot one", "2027-01-01", "2027-01-10")
dev("api/plans", first, 403)
s1 = lead("api/plans", first)["id"]
s2 = lead("api/plans", plan("Pilot two", "2027-01-11", "2027-01-20"))["id"]
ms = lead("api/plans", plan("Release", "2027-01-20", "2027-01-20", "Milestone"))["id"]
assert not other("api/work")["plans"]
base = dict(item, areaId=product["id"], sprintId=s1, milestoneId=ms, rank=10,
            title="Planned delivery", due="2020-01-01", blocker="Review needed")
root = lead("api/tickets", base)
child = lead("api/tickets", dict(base, title="Subtask", parentId=root["id"], rank=20, assignee=None))
lead("api/tickets", dict(root, parentId=child["id"]), 400)
lead("api/tickets", dict(base, parentId=child["id"]), 400)
dev("api/tickets", dict(root, rank=5), 400)
lead("api/tickets", dict(base, teamId=b, assignee=developer(b)), 400)
done = lead("api/tickets", dict(base, title="Delivered", blocker=None))
for stage in ["To Do", "In Progress", "In Review", "Testing", "Done"]:
    done = lead("api/tickets", dict(done, status=stage))
close = "api/plans/" + s1 + "/close"
other(close, {}, 404)
lead(close, dict(nextId=s1), 400)
assert lead(close, dict(nextId=s2))["moved"] == 2
lead(close, {}, 409)
lead("api/tickets", base, 400)
lead("api/tickets", root, 409)
rows = {t["id"]:t for t in lead("api/work")["tickets"]}
assert rows[done["id"]]["sprintId"] == s1
assert rows[child["id"]]["sprintId"] == s2
assert lead("api/plans/" + s2 + "/close", {})["moved"] == 2
assert len(lead("api/tickets/" + root["id"] + "/history")) == 3
# Revoke access while the session is still valid.
import subprocess
reviewer = client("reviewer")
assert reviewer("api/work")["teams"]
subprocess.run(["docker","compose","exec","-T","db","psql","-U","postgres","-d","work",
                "-v","ON_ERROR_STOP=1","-c", """DELETE FROM "Members" WHERE "Subject"='reviewer'"""],check=True)
reviewer("api/work", status=403)

# Two writers use the same revision. Exactly one change may commit.
from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
race = Barrier(2)
current = next(t for t in lead("api/work")["tickets"] if t["id"] == root["id"])
def write(rank):
    session = client("lead")
    race.wait(timeout=10)
    try:
        session("api/tickets", dict(current, rank=rank))
        return 200
    except AssertionError as error:
        if error.args[0][1] != 409:
            raise
        return 409
with ThreadPoolExecutor(max_workers=2) as pool:
    assert sorted(pool.map(write, [11,12])) == [200,409]
assert len(lead("api/tickets/" + root["id"] + "/history")) == 4

# Membership administration must respect team boundaries and current sessions.
new = dict(teamId=a, name="Pilot user", subject="pilot-user", role="Member")
member_id = lead("api/members", new)
user = client("pilot-user")
assert user("api/work")["mine"] == [member_id]
path = "api/members/" + member_id + "/access"
pause = dict(role="Member", active=False, previousRole="Member", previousActive=True)
other(path, pause, 404)
dev(path, pause, 404)
lead(path, dict(pause, role="Admin"), 400)
lead(path, pause, 204)
user("api/work", status=403)
user(page_history+"13",status=403)
user("api/page-files/"+page_v1["assetId"],status=403)
# A suspended identity can still terminate its authenticated local session.
user("api/logout", {})
user("api/work", status=401)
client(None)("api/logout", {}, 401)
user = client("pilot-user")
user("api/work", status=403)
lead(path, pause, 409)
lead("api/tickets", dict(base, sprintId=None, assignee=member_id), 400)
lead(path, dict(pause, previousActive=False, active=True, role="Viewer"), 204)
assert user("api/work")["mine"] == [member_id]
lead("api/members/" + work["mine"][0] + "/access", pause, 403)

# Effort, scheduling and team isolation
capacity = dict(memberId=developer(a), monday="2026-12-21", minutes=1800)
dev("api/capacity", capacity, 404)
other("api/capacity", capacity, 404)
lead("api/capacity", dict(capacity, monday="2026-12-22"), 400)
lead("api/capacity", capacity, 204)
lead("api/tickets", dict(current, revision=4, startDate="2021-01-01"), 400)
log = dict(id=str(uuid.uuid4()), ticketId=root["id"], day="2026-01-05", minutes=75)
reader("api/time", log, 403)
other("api/time", log, 404)
dev("api/time", log, 204)
dev("api/time", log, 204)
dev("api/time", dict(log, minutes=80), 409)
dev("api/time", dict(log, id=str(uuid.uuid4()), minutes=1440), 400)
assert len(dev("api/work")["logs"]) == 1
assert not other("api/work")["logs"] and not other("api/work")["allocations"]

# Isolate the extension cases from the product used by reporting tests.
area = lead("api/areas", dict(name="Automation lab", kind="Project", teams=[a]))
rule = dict(id=a, urgentBlocked=True, highBugs=True)
dev("api/rules", rule, 403)
lead("api/rules", rule, 204)
field = dict(teamId=a, name="Points", kind="Number")
other("api/fields", field, 403)
spec = lead("api/fields", field)
template = dict(item, areaId=area["id"], title="Weekly audit", due="2027-01-01",
                repeatDays=7, priority="Low", extras=json.dumps({spec["id"]:"3"}))
lead("api/tickets",dict(template, extras=json.dumps({spec["id"]:"invalid"})),400)
lead("api/tickets",dict(template, repeatDays=0),400)
one = lead("api/tickets", dict(template, title="Prepare", repeatDays=None, blocker="Check"))
assert one["priority"] == "Urgent"
two = lead("api/tickets", dict(template, requires=[one["id"]]))
assert two["priority"] == "High"
lead("api/tickets",dict(one, requires=[two["id"]]),400)
lead("api/tickets",dict(two, requires=[two["id"]]),400)
lead("api/tickets",dict(template, teamId=b, areaId=product["id"], assignee=developer(b), extras=None, requires=[one["id"]]),400)
def testing(t):
    for stage in ["To Do","In Progress","In Review","Testing"]:
        t=lead("api/tickets",dict(t,status=stage,blocker=None))
    return t
two=testing(two)
lead("api/tickets",dict(two,status="Done"),400)
one=lead("api/tickets",dict(testing(one),status="Done"))
lead("api/tickets",dict(two,status="Done"))
lead("api/tickets",dict(two,status="Done"),409)
copies=[t for t in lead("api/work")["tickets"] if t["previousId"]==two["id"]]
assert len(copies)==1 and copies[0]["due"]=="2027-01-08" and copies[0]["status"]=="Backlog"
lead("api/views",dict(name="Mine",filters='{"query":"Weekly audit"}'),204)
view=lead("api/work")["views"][0]
assert not dev("api/work")["views"]
dev("api/views/"+view["id"]+"/remove",{},404)
lead("api/views/"+view["id"]+"/remove",{},204)

# Release readiness and issue ownership
delivery=dict(teamId=a,areaId=area["id"],kind="Release",name="v1.0",state="Planned",
              severity="Medium",owner=developer(a),target="2027-01-01",notes="Pilot")
dev("api/delivery",delivery,403)
version=lead("api/delivery",delivery)
lead("api/delivery",delivery,409)
issue=lead("api/delivery",dict(delivery,kind="Issue",name="Missing field",state="Open"))
lead("api/delivery",dict(issue,state="Resolved"))
lead("api/delivery",dict(delivery,kind="Risk",name="Schedule",state="Open",owner=developer(b)),400)
lead("api/delivery",dict(delivery,kind="Risk",name="Schedule",state="Open",severity="High"))
assert not other("api/work")["deliveries"]
ready=lead("api/delivery",dict(version,state="Ready"))
pending=lead("api/tickets",dict(copies[0],releaseId=version["id"]))
lead("api/delivery",dict(ready,state="Released"),409)
lead("api/tickets",dict(pending,releaseId=None))
lead("api/tickets",dict(one,releaseId=version["id"]))
released=lead("api/delivery",dict(ready,state="Released",approvedBy=developer(b),readyBy=developer(b)))
assert released.get("approvedBy") is None and released["readyBy"]==ready["readyBy"]
lead("api/delivery",dict(released,state="Planned"),409)
other("api/teams/"+a+"/metrics",status=404)
assert any(p["closed"] and p["completed"]==1 for p in lead("api/teams/"+a+"/metrics"))
import hmac, hashlib
def hook(event,payload,status=204,key=b"disposable-test-key"):
    data=json.dumps(payload).encode()
    signature=hmac.new(key,data,hashlib.sha256).hexdigest()
    req=Request("http://127.0.0.1:8080/hooks/github",data,{"Content-Type":"application/json",
        "X-GitHub-Event":event,"X-Hub-Signature-256":"sha256="+signature})
    try:
        response=build_opener().open(req,timeout=10)
    except HTTPError as e:
        response=e
    assert response.code==status,(response.code,response.read()[:300])
alpha=next(t["id"] for t in work["teams"] if t["name"]=="Alpha")
code_area=lead("api/areas",dict(name="Code demo",kind="Project",teams=[alpha]))
target=lead("api/tickets",dict(item,areaId=code_area["id"],teamId=alpha,assignee=developer(alpha),title="Code demo"))
ref="PM:"+target["id"]
repo=dict(full_name="example/pilot")
push=dict(repository=repo,commits=[dict(id="a"*40,message="Change "+ref,timestamp="2026-01-01T00:00:00Z")])
hook("push",push,401,b"invalid")
hook("push",dict(push,repository=dict(full_name="other/repo")),403)
hook("push",push)
hook("push",push)
pr=dict(number=12,merged=False,state="open",title="Fix",body=ref,updated_at="2026-01-01T00:00:00Z")
for snapshot in [pr,dict(pr,merged=True,updated_at="2026-01-02T00:00:00Z"),pr]:
    hook("pull_request",dict(repository=repo,pull_request=snapshot))
path="api/tickets/"+target["id"]+"/code"
assert sorted(x["state"] for x in dev(path))==["Committed","Merged"]
other(path,status=404)

today=lead("api/work")["today"]
live_plan=lead("api/plans",plan("Today cycle",today,today))
scheduled_item=lead("api/tickets",dict(template,repeatDays=None,sprintId=live_plan["id"],title="Chart sample"))
metrics=lead("api/teams/"+a+"/metrics")
series=next(x["points"] for x in metrics if x["id"]==live_plan["id"])
assert series==[dict(day=today,scope=1,remaining=1)]

# Governance and local mail capture
ops=lead("api/teams",dict(name="Governance QA",workspace=work["teams"][0]["workspace"]))["id"]
staff=lead("api/members",dict(teamId=ops,subject="staff",name="Test staff",role="Member"))
worker=client("staff")
area=lead("api/areas",dict(name="Governance tests",teams=[ops],kind="Project"))
edges=["Backlog>To Do","To Do>In Progress","In Progress>In Review","In Review>Testing","Testing>Done","In Progress>Testing"]
flow=dict(id=ops,edges=edges,reasons=["In Progress>Testing"],revision=0)
worker("api/workflow",flow,403)
lead("api/workflow",dict(flow,edges=edges[:-2],reasons=[]),400)
lead("api/workflow",flow)
lead("api/workflow",flow,409)
prefs=dict(id=staff,assignment=True,mention=True,reminder=True,days=1,email="unauthorized@example.invalid")
other("api/preferences",prefs,404)
worker("api/preferences",prefs,204)
task=lead("api/tickets",dict(item,teamId=ops,areaId=area["id"],assignee=staff,due=today,title="Check reminder"))
worker("api/tickets/"+task["id"]+"/notes",dict(id=str(uuid.uuid4()),body="Review",mention=staff),204)
rights=dict(canComment=False,canLog=False,canComplete=False,canDelivery=True)
endpoint="api/members/"+staff+"/rights"
worker(endpoint,rights,404)
lead(endpoint,rights,204)
worker("api/tickets/"+task["id"]+"/notes",dict(id=str(uuid.uuid4()),body="Denied"),403)
worker("api/time",dict(id=str(uuid.uuid4()),ticketId=task["id"],day=today,minutes=5),403)
worker("api/delivery",dict(delivery,teamId=ops,areaId=area["id"],owner=staff))
# Release checklist authorization, mandatory gates and server attribution.
check_release=dict(delivery,teamId=ops,areaId=area["id"],owner=staff,name="Checklist QA",
                   readinessChecklist=json.dumps([dict(label="QA",required=True,complete=False)]))
worker("api/delivery",check_release,403)
check_version=lead("api/delivery",check_release)
check_items=json.loads(check_version["readinessChecklist"])
assert check_items[0]["id"] and not check_items[0]["complete"]
worker("api/delivery",dict(check_version,readinessChecklist="[]"),403)
check_ready=lead("api/delivery",dict(check_version,state="Ready"))
lead("api/delivery",dict(check_ready,state="Released"),409)
check_items[0].update(complete=True,completedBy=developer(b),completedAt="2000-01-01T00:00:00Z")
check_ready=worker("api/delivery",dict(check_ready,readinessChecklist=json.dumps(check_items)))
actual=json.loads(check_ready["readinessChecklist"])[0]
assert actual["completedBy"]==staff and not actual["completedAt"].startswith("2000")
assert actual["id"]==check_items[0]["id"]
assert lead("api/delivery",dict(check_ready,state="Released"))["state"]=="Released"
assert "Release check completed" in [event["action"] for event in lead("api/audit/"+ops)]
for stage in ["To Do","In Progress"]:
    task=worker("api/tickets",dict(task,status=stage))
worker("api/tickets",dict(task,status="Testing"),400)
task=worker("api/tickets",dict(task,status="Testing",reason="Reviewed offline"))
worker("api/tickets",dict(task,status="Done"),403)
worker("api/audit/"+ops,status=404)
# Revoked administrators must not retain administrative privileges in existing sessions.
# Use an isolated team so the fixture's other governance scenarios remain unchanged.
rev_team=lead("api/teams",dict(name="Revocation QA",workspace=work["teams"][0]["workspace"]))["id"]
rev_staff=lead("api/members",dict(teamId=rev_team,subject="revocation-staff",name="Revocation staff",role="Member"))
rev_admin=next(m["id"] for m in lead("api/work")["members"] if m["teamId"]==rev_team and m["id"] in lead("api/work")["mine"])
# Hold the exact team row lock used by the API, observe the request waiting,
# then revoke the administrator before releasing the lock.
import time
def sql_command(sql):
    return subprocess.check_output(["docker","compose","exec","-T","db","psql","-U","postgres","-d","work",
                                    "-v","ON_ERROR_STOP=1","-At","-c",sql],text=True).strip()
locker=subprocess.Popen(["docker","compose","exec","-T","db","psql","-U","postgres","-d","work",
                         "-v","ON_ERROR_STOP=1","-At"],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
try:
    locker.stdin.write(f"""BEGIN;
SELECT 1 FROM "Teams" WHERE "Id"='{rev_team}' FOR UPDATE;
SELECT 'revocation-lock-ready';
""")
    locker.stdin.flush()
    for line in locker.stdout:
        if line.strip()=="revocation-lock-ready": break
    else: raise AssertionError("team lock not acquired")
    with ThreadPoolExecutor(max_workers=1) as pool:
        pending=pool.submit(lead,"api/members",dict(teamId=rev_team,subject="race-denied",name="Race denied",role="Member"),403)
        try:
            deadline=time.monotonic()+5
            while time.monotonic()<deadline:
                waiting=sql_command("SELECT count(*) FROM pg_stat_activity WHERE wait_event_type='Lock' AND query LIKE '%Teams%FOR UPDATE%'")
                if int(waiting)>0: break
                if pending.done(): raise AssertionError("request did not wait for team lock")
                time.sleep(.1)
            else: raise AssertionError("request never reached team lock")
            locker.stdin.write(f"""UPDATE "Members" SET "Role"='Member' WHERE "Id"='{rev_admin}';
COMMIT;
""")
            locker.stdin.flush()
        finally:
            locker.stdin.close()
        pending.result(timeout=12)
finally:
    if not locker.stdin.closed: locker.stdin.close()
    locker.wait(timeout=10)
assert locker.returncode==0
assert not any(m["name"]=="Race denied" and m["teamId"]==rev_team for m in lead("api/work")["members"])
# Fixture-only direct update models an administrator revoked by an external authority.
subprocess.run(["docker","compose","exec","-T","db","psql","-U","postgres","-d","work",
                "-v","ON_ERROR_STOP=1","-c",f"""UPDATE "Members" SET "Role"='Member' WHERE "Id"='{rev_admin}'"""],check=True)
lead("api/members",dict(teamId=rev_team,subject="denied-new",name="Denied",role="Member"),403)
lead("api/workflow",dict(flow,id=rev_team),403)
lead("api/members/"+rev_staff+"/rights",rights,404)
lead("api/audit/"+rev_team,status=404)
assert not any(m["name"]=="Denied" and m["teamId"]==rev_team for m in lead("api/work")["members"])
subprocess.run(["docker","compose","exec","-T","db","psql","-U","postgres","-d","work",
                "-v","ON_ERROR_STOP=1","-c",f"""UPDATE "Members" SET "Role"='Admin' WHERE "Id"='{rev_admin}'"""],check=True)

actions=[event["action"] for event in lead("api/audit/"+ops)]
assert {"Team created","Member added","Permissions changed","Workflow published","Delivery saved"} <= set(actions)
import time
def mail():
    return json.load(build_opener().open("http://127.0.0.1:18025/api/v1/messages",timeout=5))["messages"]
for _ in range(15):
    if len(mail())>=3: break
    time.sleep(1)
time.sleep(3)
messages=mail()
assert len(messages)==3, [m["Subject"] for m in messages]
assert all(m["To"][0]["Address"]=="demo@example.invalid" for m in messages)
assert {m["Subject"].split(" · ")[-1] for m in messages}=={"Assigned","Mentioned","Deadline reminder"}
worker("api/preferences",dict(prefs,assignment=False,mention=False,reminder=False),204)

# Workspace-wide settings require administration of every team.
settings=lead("api/work")
assert settings["editable"]==[] # Other has a different lead
profile=settings["workspaces"][0]
other("api/workspace",profile,403)
dev("api/workspace",profile,403)
lead("api/workspace",profile,403)

# The server derives personal profile identity from the authenticated session.
profile_input=dict(name="Test alias",jobTitle="QA",theme="Dark",language="am",
                   landing="Calendar",compact=True,revision=0,subject="lead")
client(None)("api/profile",profile_input,401)
worker("api/profile",dict(profile_input,language="unknown"),400)
worker("api/profile",profile_input,204)
worker("api/profile",profile_input,409)
personal=worker("api/work")["personal"]
assert personal["revision"]==1 and personal["language"]=="am" and "subject" not in personal
assert lead("api/work")["personal"] is None
worker("api/profile",dict(profile_input,theme="System",revision=1),204)
assert worker("api/work")["personal"]["revision"]==2

# Only verified team managers can subscribe. A receipt suppresses repeat scans.
worker("api/brief-subscriptions",dict(id=staff,enabled=True),403)
sub=dict(id=work["mine"][0],enabled=True)
lead("api/brief-subscriptions",sub,204)
def reports():
    return [m for m in mail() if m["Subject"].endswith("Weekly executive report")]
for _ in range(15):
    if reports(): break
    time.sleep(1)
time.sleep(3)
assert len(reports())==1
assert reports()[0]["To"][0]["Address"]=="demo@example.invalid"
lead("api/brief-subscriptions",dict(sub,enabled=False),204)
assert not lead("api/work")["subscriptions"]
