import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { bootstrapApplication } from '@angular/platform-browser';

interface Team { id:string; name:string; workspace:string }
interface Person { id:string; teamId:string; name:string; role:string }
interface Area { id:string; name:string; kind:string; productId:string|null; teams:string[]; archived:boolean }
interface Ticket {
  id?:string; teamId:string; areaId:string; title:string; description:string;
  kind:string; priority:string; status:string; due:string|null; assignee:string|null; revision:number;
}
interface Work { teams:Team[]; mine:string[]; members:Person[]; areas:Area[]; tickets:Ticket[] }

@Component({
  selector:'work-root', imports:[FormsModule],
  templateUrl:'./work.html', styleUrl:'./work.css'
})
class WorkApp {
  work = signal<Work|null>(null);
  message = signal('');
  history = signal<string[]>([]);
  team = '';
  area = '';
  name = '';
  kind = 'Product';
  parent:string|null = null;
  draft:Ticket|null = null;
  constructor() { void this.refresh(); }
  get people() { return this.work()?.members.filter(m => m.teamId === this.team) ?? []; }
  get role() { return this.people.find(m => this.work()?.mine.includes(m.id))?.role; }
  get lead() { return this.role === 'Admin' || this.role === 'Lead'; }
  get areas() { return this.work()?.areas.filter(a => a.teams.includes(this.team)) ?? []; }
  get selected() { return this.areas.find(a => a.id === this.area); }
  get archived() { return this.selected?.archived || this.areas.some(a => a.id === this.selected?.productId && a.archived); }
  get tickets() { return this.work()?.tickets.filter(t => t.teamId === this.team && t.areaId === this.area) ?? []; }
  person(id:string|null) { return this.people.find(m => m.id === id)?.name ?? 'Unassigned'; }
  reset() { this.area = this.areas[0]?.id ?? ''; this.parent = null; this.draft = null; }
  async refresh() {
    try {
      const r = await fetch('/api/work');
      if (!r.ok) { this.work.set(null); this.message.set(r.status === 403 ? 'Ask your administrator for team access.' : 'Sign in to view your teams.'); return; }
      this.work.set(await r.json());
      if (!this.team) { this.team = this.work()?.teams[0]?.id ?? ''; this.reset(); }
      this.message.set('');
    } catch { this.message.set('Unable to connect.'); }
  }
  async post(path:string, body:unknown) {
    try {
      const r = await fetch('/api/'+path, {method:'POST', headers:{'X-Work':'1','Content-Type':'application/json'},body:JSON.stringify(body)});
      if (!r.ok) { this.message.set(r.status === 409 ? 'Work changed or was archived. Reload before editing.' : 'Unable to save. Check access and required fields.'); return; }
      if (path === 'logout') { location.reload(); return; }
      if (path === 'areas') { this.area = (await r.json()).id; this.name = ''; }
      this.draft = null;
      await this.refresh();
    } catch { this.message.set('Connection interrupted. Reload to confirm changes.'); }
  }
  createArea() { void this.post('areas',{name:this.name, kind:this.kind, teams:[this.team], productId:this.kind === 'Project' ? this.parent : null}); }
  async edit(t?:Ticket) {
    this.history.set([]);
    this.draft = t ? {...t} : {title:'',description:'',teamId:this.team,areaId:this.area,kind:'Task',priority:'Normal',status:'Backlog',assignee:null,due:null,revision:0};
    if (!t) return;
    const r = await fetch('/api/tickets/'+t.id+'/history');
    if (r.ok && this.draft?.id === t.id) this.history.set((await r.json()).map((c:{snapshot:string;actor:string;at:string}) => {
      const v:Ticket = JSON.parse(c.snapshot);
      return [new Date(c.at).toLocaleString(), this.person(c.actor),v.title,v.status,this.person(v.assignee),v.priority,v.due].filter(Boolean).join(' · ');
    }));
  }
}
bootstrapApplication(WorkApp);
