import { NgTemplateOutlet } from '@angular/common';
import { am } from './am';

import { HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { ElementRef, ViewChild } from '@angular/core';
import { Component, signal, inject, ChangeDetectorRef } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { bootstrapApplication } from '@angular/platform-browser';

interface Profile {id:string;organization:string;name:string;contact:string;accent:string;landing:string;priority:string;revision:number}
interface Team { id:string; name:string; workspace:string }
interface Person { canComment:boolean; canLog:boolean; canComplete:boolean; canDelivery:boolean; active:boolean; id:string; teamId:string; name:string; role:string }
interface Area { contributors?:string[]|null;projectRevision:number; description?:string|null;startDate?:string|null;targetDate?:string|null;leadId?:string|null; id:string; name:string; kind:string; productId:string|null; teams:string[]; archived:boolean }
interface Plan {id:string; teamId:string; kind:string; name:string; start:string; end:string; closed:boolean}
interface ReleaseCheck {id?:string|null;completedBy?:string|null;completedAt?:string|null;label:string;required:boolean;complete:boolean;evidence:string|null}
interface Delivery {
  readinessChecklist?:string|null;
  readyBy?:string|null;approvedBy?:string|null;reviewRequired?:boolean;
  id?:string;teamId:string;areaId:string;kind:string;name:string;state:string;
  severity:string;owner:string|null;target:string|null;notes:string;revision:number;
}
interface SprintResult {
  id:string;name:string;completed:number;closed:boolean;
  points:{day:string;scope:number;remaining:number}[];
}
interface Ticket {
  releaseId?:string|null;
  requires?:string[]|null; repeatDays?:number|null; extras?:string|null; previousId?:string|null;
  startDate?:string|null; estimateMinutes?:number|null;
  parentId?:string|null; sprintId?:string|null; milestoneId?:string|null; rank?:number;
  blocker?:string|null; reason?:string|null; id?:string; teamId:string; areaId:string; title:string; description:string;
  kind:string; priority:string; status:string; due:string|null; assignee:string|null; revision:number;
}
interface Note {id:string; author:string; at:string; body:string; mention:string|null; filename:string|null}
interface AccountProfile {
  name:string; jobTitle:string; theme:string; language:string;
  landing:string; compact:boolean; revision:number;
}
interface Meeting {
  id?:string;teamId:string;areaId:string;name:string;day:string;notes:string;actions:string;
  revision:number;count:number;intervalDays:number;
}
interface Card {
  actionAreaId?:string|null;
  id?:string; teamId:string; planId:string|null; name:string; body:string; actions:string;
  kind:string; priority:string; estimateMinutes:number|null; revision:number;
}
interface Placement {id:string;departmentId:string;parentId:string|null;revision:number}
interface Objective {
  weight:number;rollup:boolean;aggregate?:number|null;
  level:string;parentId:string|null;automatic:boolean;
  id?:string;teamId:string;title:string;owner:string;start:string;end:string;
  areas:string[];tasks:string[];results:string[];baselines:number[];targets:number[];values:number[];
  reviewers:string[];state:string;feedback:string;step:number;revision:number;
}
interface Budget {teamId:string;areaId:string;amount:number;rate:number;revision:number}
interface PageNote {formatted?:boolean;assetId?:string|null;filename?:string|null;removeAsset?:boolean;pageId?:string;teamId:string;areaId:string;title:string;body:string;revision:number;author?:string;at?:string}
interface ProjectKit {id?:string;teamId:string;name:string;steps:string[];sequential:boolean;revision:number}
interface Discussion {id:string;teamId:string;areaId:string;parentId:string|null;channel:string;body:string;author:string;at:string}
interface Work {
  editableProducts:string[];
  posts:Discussion[];
  notices:{id:string;postId:string;day:string;kind:string}[];
  threadSettings:{id:string;mode:string}[];
  pools:string[][];subscriptions:string[];pages:PageNote[];kits:ProjectKit[];
  briefs:{teamId:string;monday:string;generated:string;completed:number;logged:number;open:number;overdue:number;risks:number;pending:number;labor:number;other:number;conflicts:number}[];
  forecasts:{warningPercent:number;graceDays:number;teamId:string;areaId:string;originalLabor:number;originalOther:number;originalFinish:string;other:number;finish:string;revision:number}[];
  expenses:{actor:string;state:string;reviewer:string|null;decision:string|null;id:string;areaId:string;teamId:string;amount:number;category:string;day:string;reference:string;voidReason:string|null}[];
  reservations:{areaId:string;teamId:string;memberId:string;monday:string;minutes:number;revision:number}[];
  budgets:Budget[];
  charges:{teamId:string;areaId:string;cost:number;minutes:number;sheetId:string;rate:number}[];
  sheets:{id:string;teamId:string;memberId:string;monday:string;minutes:number;note:string;state:string;revision:number}[];
  departments:{id:string;workspace:string;name:string}[];
  placements:Placement[];
  quarters:{teamId:string;objectiveId:string;year:number;quarter:number;score:number;notes:string;actor:string;at:string}[];
  objectives:Objective[];
  meetings:Meeting[];
  actionLinks:{teamId:string;sourceId:string;ticketId:string}[];
  utcToday:string;
  throughput:{teamId:string;monday:string;total:number}[];
  cards:Card[];
  dashboard:{queues:boolean;links:boolean;deadlines:boolean;days:number;revision:number}|null;
  personal:AccountProfile|null;
  workspaces:Profile[]; editable:string[];
  mailReady:boolean;
  preferences:{id:string;assignment:boolean;mention:boolean;reminder:boolean;days:number}[];
  workflows:{id:string;edges:string[];reasons:string[];revision:number}[];
  deliveries:Delivery[];
  fields:{id:string;teamId:string;name:string;kind:string}[];
  rules:{id:string;urgentBlocked:boolean;highBugs:boolean;requireChecklist:boolean;resetChecklist:boolean;releaseApproval:boolean}[];
  views:{name:string;id:string;filters:string}[];
  logs:{ticketId:string;memberId:string;day:string;minutes:number}[];
  allocations:{memberId:string;monday:string;minutes:number}[];
  plans:Plan[]; today:string;
  alerts:{id:string;ticketId:string;kind:string}[];
  policies:{id:string;allowReopen:boolean;allowDirectApproval:boolean}[]; teams:Team[]; mine:string[]; members:Person[]; areas:Area[]; tickets:Ticket[] }

@Component({
  selector:'work-root', imports:[FormsModule,NgTemplateOutlet],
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
  view = 'My Tasks';
  stages = ['Backlog','To Do','In Progress','In Review','Testing','Done'];
  product = ''; project = ''; priority = ''; until = '';
  notes = signal<Note[]>([]);
  comment = ''; mention:string|null = null;
  file:File|null = null;
  noteId = ''; sending = signal(false);
  get policy() { return this.work()?.policies.find(p=>p.id===this.team); }
  taskSlice='All assignments';
  readonly slices=['All assignments','Open','Overdue','Blocked','Done'];
  matchesSlice(t:Ticket,key:string){
    if(key==='All assignments')return true;
    if(t.status==='Done')return key==='Done';
    if(key==='Overdue')return !!t.due && t.due<(this.work()?.today??'');
    return key==='Blocked'?!!t.blocker:key==='Open';
  }
  sliceCount(items:Ticket[],key:string){
    return items.filter(t=>this.matchesSlice(t,key)).length;
  }
  get focusGroups(){
    const w=this.work();
    if(!w)return [];
    const mine=new Set(w.mine);
    const roles=new Map(w.members.filter(m=>m.active&&mine.has(m.id)).map(m=>[m.teamId,m.role]));
    return [
      {role:'Admin',title:'Assign an owner',test:(t:Ticket)=>!t.assignee},
      {role:'Lead',title:'Resolve blockers',test:(t:Ticket)=>!!t.blocker},
      {role:'Member',title:'Your next tasks',test:(t:Ticket)=>!!t.assignee&&mine.has(t.assignee)},
      {role:'Viewer',title:'Upcoming deadlines',test:(t:Ticket)=>!!t.due&&t.due>=w.today}
    ].filter(g=>[...roles.values()].includes(g.role)).map(g=>({
      ...g,items:w.tickets.filter(t=>roles.get(t.teamId)===g.role&&t.status!=='Done'&&g.test(t))
        .sort((a,b)=>(a.due||'9999').localeCompare(b.due||'9999'))
    }));
  }
  get personal() {
    const w = this.work();
    return w?.tickets.filter(t => t.assignee && w.mine.includes(t.assignee)
      && (!this.product || t.areaId === this.product || w.areas.find(a=>a.id===t.areaId)?.productId===this.product)
      && (!this.project || t.areaId===this.project)
      && (!this.priority || t.priority===this.priority)
      && (!this.until || (t.due && t.due<=this.until)))
      .sort((a,b)=>(a.due||'9999').localeCompare(b.due||'9999')) ?? [];
  }
  selectCode(element:HTMLElement){
    const range=document.createRange();
    range.selectNodeContents(element);
    const selection=window.getSelection();
    selection?.removeAllRanges();
    selection?.addRange(range);
  }
  completionPercent(items:Ticket[]){
    return items.length?Math.round(100*this.completed(items)/items.length):0;
  }
  boardFilter='All cards';
  boardQuery='';
  get boardItems(){
    const query=this.boardQuery.trim().toLowerCase();
    return this.tickets.filter(t=>
      (this.boardFilter==='All cards'||this.matchesSlice(t,this.boardFilter)) &&
      (!query || [t.title,t.id,this.person(t.assignee)].some(value=>value?.toLowerCase().includes(query))));
  }
  column(stage:string) { return this.boardItems.filter(t=>t.status===stage); }
  distribution(items:Ticket[]){
    return this.stages.map(stage=>({stage,count:items.filter(t=>t.status===stage).length}));
  }
  label(t:Ticket) {
    const w = this.work();
    return w?.teams.find(x=>x.id===t.teamId)?.name+' / '+w?.areas.find(x=>x.id===t.areaId)?.name;
  }
  ticket(id:string) { return this.work()?.tickets.find(t=>t.id===id); }
  get options() {
    const s = this.draft?.id ? this.ticket(this.draft.id)?.status : 'Backlog';
    if(!this.draft?.id && this.flow)return this.transitions('Backlog').filter(x=>x==='Backlog'||(x==='To Do'&&!this.requiresReason('Backlog',x)));
    return s ? this.transitions(s) : [];
  }
  transitions(s:string){
    const choices=this.flow?[s,...this.stages.filter(to=>this.flow?.edges.includes(s+'>'+to))]:this.defaults(s);
    return choices.filter(x=>x!=='Done'||s==='Done'||this.me?.canComplete);
  }
  defaults(s:string){
    const next:Record<string,string[]> = {
      'Backlog':['To Do'], 'To Do':['Backlog','In Progress'], 'In Progress':['In Review'],
      'In Review':['In Progress','Testing',...(this.policy?.allowDirectApproval ? ['Done'] : [])],
      'Testing':['In Progress','Done'], 'Done':this.policy?.allowReopen ? ['In Progress'] : []
    };
    return s ? [s,...next[s]] : [];
  }
  get needsReason() {
    return !!this.draft?.id && this.requiresReason(this.ticket(this.draft.id)?.status||'',this.draft.status);
  }
  async send() {
    const d = this.draft, file = this.file;
    if (!d?.id || this.sending()) return;
    if (file && file.size>2097152) { this.message.set('Choose a file up to 2 MiB.'); return; }
    this.sending.set(true);
    try {
      let data:string|null=null;
      if (file) {
        const bytes = new Uint8Array(await file.arrayBuffer());
        let binary='';
        for(let i=0;i<bytes.length;i+=8192) binary+=String.fromCharCode(...bytes.subarray(i,i+8192));
        data=btoa(binary);
      }
      if(this.draft!==d) return;
      const r=await fetch('/api/tickets/'+d.id+'/notes',{method:'POST',
        headers:{'Content-Type':'application/json','X-Work':'1'},
        body:JSON.stringify({id:this.noteId,body:this.comment,mention:this.mention,filename:file?.name??null,data})});
      if(!r.ok) throw new Error();
      if(this.draft===d) {
        this.comment=''; this.file=null; this.mention=null; this.noteId=crypto.randomUUID();
        this.message.set(''); await this.loadNotes(d.id);
      }
    } catch { this.message.set('Unable to confirm comment. Retry with the same content.'); }
    finally { this.sending.set(false); }
  }
  async loadNotes(id:string) {
    const r=await fetch('/api/tickets/'+id+'/notes');
    if(r.ok && this.draft?.id===id) this.notes.set(await r.json());
  }
  planName=''; planKind='Sprint'; start=''; end=''; sprint=''; nextId:string|null=null;
  reportTeam=''; reportProduct=''; reportProject=''; reportPlan=''; metric='Open'; owner='';
  metrics=['Open','Blocked','Overdue','Unassigned','Done'];
  get plans(){return this.work()?.plans.filter(p=>p.teamId===this.team)??[];}
  get current(){return this.plans.find(p=>p.id===this.sprint);}
  card:Card|null=null;
  get templates(){return this.work()?.cards.filter(c=>c.teamId===this.team&&!c.planId)??[];}
  get review(){return this.work()?.cards.find(c=>c.teamId===this.team&&c.planId===this.sprint);}
  startCard(planId:string|null,existing?:Card){
    this.card=existing?{...existing}:{teamId:this.team,planId,name:'',body:'',actions:'',
      kind:'Task',priority:'Normal',estimateMinutes:null,revision:0};
  }
  useTemplate(c:Card){
    if(c.teamId!==this.team || !this.lead || this.archived)return;
    void this.edit();
    Object.assign(this.draft!,{title:c.name,description:c.body,kind:c.kind,priority:c.priority,estimateMinutes:c.estimateMinutes});
  }
  dragged='';
  ordering=false;
  get reorderable(){return this.lead&&!this.sprint&&this.planFilter==='All items'&&!this.urgentFirst&&!this.ordering;}
  beginRank(event:DragEvent,t:Ticket){
    if(!this.reorderable||!event.dataTransfer||!t.id){event.preventDefault();return;}
    this.dragged=t.id;
    event.dataTransfer.effectAllowed='move';
    event.dataTransfer.setData('text/plain',t.id);
  }
  async moveRank(id:string,index:number){
    this.dragged='';
    if(!this.reorderable)return;
    const items=this.backlog.map(t=>({id:t.id,revision:t.revision}));
    const from=items.findIndex(t=>t.id===id);
    if(from<0||from===index||index<0||index>=items.length)return;
    items.splice(index,0,items.splice(from,1)[0]);
    this.ordering=true;
    try{await this.post('planning/order',{teamId:this.team,items});}
    finally{this.ordering=false;}
  }
  urgentFirst=false;
  waiting(t:Ticket){return (t.requires??[]).filter(id=>this.ticket(id)?.status!=='Done').length;}
  children(id:string){return this.tickets.filter(t=>t.parentId===id);}
  completed(items:Ticket[]){return items.filter(t=>t.status==='Done').length;}
  private readonly changes=inject(ChangeDetectorRef);
  related(t:Ticket,child=false){
    this.closeTask();
    if(this.draft)return;
    // Tear down the previous form before binding controls to the related task.
    this.changes.detectChanges();
    void this.edit(child?undefined:t);
    if(child && this.draft)Object.assign(this.draft,{parentId:t.id});
    this.changes.detectChanges();
  }
  planFilter='All items';
  readonly planFilters=['All items','High or urgent','Unassigned','Missing estimates','Blocked','Ready to plan'];
  planningItems(items:Ticket[],filter:string){
    if(filter==='All items')return items;
    return items.filter(t=>t.status!=='Done' && (
      filter==='High or urgent'?['High','Urgent'].includes(t.priority):
      filter==='Unassigned'?!t.assignee:
      filter==='Missing estimates'?!t.estimateMinutes:
      filter==='Ready to plan'?!!t.assignee&&!!t.estimateMinutes&&!t.blocker&&!this.waiting(t):
      this.waiting(t)||!!t.blocker));
  }
  loadFilter='Everyone';
  get visibleCapacity(){
    return this.capacity.filter(c=>this.loadFilter==='Everyone' ||
      (this.loadFilter==='Capacity unset'?c.limit===undefined:
       this.loadFilter==='Over capacity'?c.limit!==undefined&&c.load>c.limit:
       c.limit!==undefined&&c.load<c.limit));
  }
  loadShare(minutes:number,load:number,limit?:number){
    return 100*minutes/Math.max(load,limit??0,1);
  }
  get scopeStats(){
    const open=this.backlog.filter(t=>t.status!=='Done');
    return {waiting:open.filter(t=>this.waiting(t)||t.blocker).length,
      missing:open.filter(t=>!t.estimateMinutes).length,
      minutes:open.reduce((sum,t)=>sum+(t.estimateMinutes??0),0)};
  }
  get weeklySummary(){
    const rows=this.capacity;
    return {over:rows.filter(c=>c.limit!==undefined&&c.load>c.limit).length,
      unset:rows.filter(c=>c.limit===undefined).length,
      spare:rows.reduce((n,c)=>n+Math.max(0,(c.limit??0)-c.load),0),
      excess:rows.reduce((n,c)=>n+Math.max(0,c.load-(c.limit??c.load)),0)};
  }
  get backlog(){
    const order=['Urgent','High','Normal','Low'];
    return this.work()?.tickets.filter(t=>t.teamId===this.team &&
      (this.sprint ? t.sprintId===this.sprint : !t.sprintId && t.status!=='Done' && this.areas.some(a=>a.id===t.areaId&&!a.archived)))
      .sort((a,b)=>(this.urgentFirst?order.indexOf(a.priority)-order.indexOf(b.priority):0)||(a.rank??0)-(b.rank??0)||a.title.localeCompare(b.title))??[];
  }
  get scope(){
    const w=this.work();
    return w?.tickets.filter(t=>(!this.reportTeam||t.teamId===this.reportTeam)
      && (!this.reportProject||t.areaId===this.reportProject)
      && (!this.reportPlan||t.sprintId===this.reportPlan||t.milestoneId===this.reportPlan)
      && (!this.reportProduct||t.areaId===this.reportProduct||
          w.areas.find(a=>a.id===t.areaId)?.productId===this.reportProduct))??[];
  }
  matching(metric:string){
    const today=this.work()?.today??'';
    return this.scope.filter(t=>metric==='Done'?t.status==='Done':t.status!=='Done'&&
      (metric==='Open'||(metric==='Blocked'&&!!t.blocker)||(metric==='Overdue'&&!!t.due&&t.due<today)
        ||(metric==='Unassigned'&&!t.assignee)));
  }
  get workload(){
    const w=this.work();
    const open=this.matching('Open');
    return (w?.members??[]).map(m=>({id:m.id,name:m.name,team:w?.teams.find(t=>t.id===m.teamId)?.name,
      count:open.filter(t=>t.assignee===m.id).length})).filter(m=>m.count).sort((a,b)=>b.count-a.count);
  }
  get results(){return this.matching(this.metric).filter(t=>!this.owner||t.assignee===this.owner);}
  get parents(){return this.tickets.filter(t=>!t.parentId&&t.id!==this.draft?.id);}
  async addPlan(){
    await this.post('plans',{teamId:this.team,kind:this.planKind,name:this.planName,
      start:this.planKind==='Sprint'?this.start:this.end,end:this.end});
  }
  async closeSprint(){
    if(!this.current || !confirm('Close '+this.current.name+' and move its unfinished tasks?'))return;
    await this.post('plans/'+this.sprint+'/close',{nextId:this.nextId});
    this.nextId=null;
  }
  adminTeam=''; teamName=''; memberName=''; subject=''; accessRole='Member'; search='';
  busy=signal(false);
  get adminTeams(){
    const w=this.work();
    return w?.teams.filter(t=>w.members.some(m=>w.mine.includes(m.id)&&m.role==='Admin'&&m.teamId===t.id))??[];
  }
  get managed(){return this.adminTeams.find(t=>t.id===this.adminTeam)??this.adminTeams[0];}
  get directory(){
    return this.work()?.members.filter(m=>m.teamId===this.managed?.id &&
      m.name.toLowerCase().includes(this.search.trim().toLowerCase()))??[];
  }
  get recipients(){return this.people.filter(m=>m.active);}
  accounts=signal<{id:string;name:string;role:string}[]>([]);
  settings=signal<Profile|null>(null);
  get profile(){
    const w=this.work();
    return w?.workspaces.find(p=>p.id===w.teams.find(t=>t.id===this.team)?.workspace)??w?.workspaces[0];
  }
  get displayName(){
    const w=this.work();
    return w?.personal?.name??w?.members.find(m=>w.mine.includes(m.id))?.name??'';
  }
  get groups(){
    const sections=[
      {title:'Workspace',items:['Dashboard','Products','Teams','Projects','My Tasks','Inbox','Search']},
      {title:'Execution',items:['Discussions','Timesheets','Knowledge','Templates','List','Board','Planning','Calendar','Gantt','Delivery','Meetings','Roadmap']},
      {title:'Insights',items:['Executive','Portfolio','Availability','Budgets','Weekly reports','Project controls','Objectives','Organization','Quarterly reviews','Sprints','Capacity','Reports']},
      {title:'Manage',items:['Profile','Workflow','Notifications','Administration','Settings']}
    ];
    return sections.map(s=>({...s,items:s.items.filter(x=>this.tabs.includes(x))}));
  }
  icons:Record<string,string>={
    Profile:'M16 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0 M4 21v-2a8 6 0 0 1 16 0v2z',
    Teams:'M15 21v-2a6 6 0 0 0-12 0v2 M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8 M16 4a4 4 0 0 1 0 7 M17 14q5 1 5 7',
    Products:'M12 2 2 7l10 5 10-5z M2 12l10 5 10-5 M2 17l10 5 10-5',
    Projects:'M3 6V4h7l3 3h8v13H3z M3 10h18',
    Dashboard:'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
    'My Tasks':'M20 12v8H4V4h11 M8 11l4 4 9-10',
    Inbox:'M3 13l3-9h12l3 9v7H3z M3 13h5l2 3h4l2-3h5',
    Search:'M18 10a8 8 0 1 1-16 0 8 8 0 1 1 16 0 M16 16l6 6',
    List:'M8 5h13M8 12h13M8 19h13M3 5h1M3 12h1M3 19h1',
    Board:'M3 4h4v16H3z M10 4h4v10h-4z M17 4h4v13h-4z',
    Planning:'M5 5h14v16H5z M9 3h6v4H9z M9 11h6 M9 15h4',
    Calendar:'M3 5h18v16H3z M3 10h18 M7 3v4 M17 3v4',
    Gantt:'M3 3v18h18 M6 6h6 M9 11h8 M15 16h6',
    Delivery:'M5 22V3h15l-4 5 4 5H5',
    Meetings:'M3 5h18v16H3z M7 3v4 M17 3v4 M3 10h18 M7 15h5',
    Roadmap:'M3 4h8v4H3z M8 11h9v4H8z M14 18h7v3h-7z',
    Availability:'M3 4h18v16H3z M3 10h18 M8 13v4 M16 13v4',
    Discussions:'M3 4h18v13H9l-6 4z M7 9h10 M7 13h6',
    Knowledge:'M3 4h6l3 2 3-2h6v15h-6l-3 2-3-2H3z M12 6v15',
    Templates:'M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z',
    Timesheets:'M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20 M12 6v6l4 3',
    'Weekly reports':'M4 3h16v18H4z M8 8h8 M8 12h8 M8 16h5',
    'Project controls':'M3 5h18M3 12h18M3 19h18M8 2v6M16 9v6M10 16v6',
    Budgets:'M3 5h18v14H3z M3 10h18 M7 15h4',
    Organization:'M8 3h8v5H8z M12 8v5 M5 16v-3h14v3 M2 16h6v5H2z M16 16h6v5h-6z',
    'Quarterly reviews':'M4 4h16v16H4z M8 16v-5 M12 16V7 M16 16v-3',
    Objectives:'M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20 M12 7a5 5 0 1 0 0 10a5 5 0 1 0 0-10 M12 12l9-9',
    Executive:'M3 20h18M5 17V9h3v8M11 17V4h3v13M17 17v-6h3v6',
    Portfolio:'M3 7h18v13H3z M9 7V4h6v3 M3 12h18 M12 11v3',
    Sprints:'M3 17l5-8 5 5 8-10 M16 4h5v5',
    Capacity:'M3 20V9h4v11z M10 20V3h4v17z M17 20V13h4v7z',
    Reports:'M5 3h10l4 4v14H5z M9 11h6 M9 15h6',
    Workflow:'M3 3h6v6H3z M15 15h6v6h-6z M9 6h9v9 M6 9v9h9',
    Notifications:'M5 11a7 7 0 0 1 14 0v4l2 3H3l2-3z M10 21h4',
    Administration:'M12 2l8 3v6q0 7-8 11-8-4-8-11V5z M8 11l3 3 5-6',
    Settings:'M3 6h5m4 0h9 M3 12h11m4 0h3 M3 18h5m4 0h9 M8 4h4v4H8z M14 10h4v4h-4z M8 16h4v4H8z'
  };
  async demoOptions(){
    const r=await fetch('/demo/accounts');
    if(r.ok)this.accounts.set(await r.json());
  }
  async signIn(id:string){
    const r=await fetch('/demo/signin/'+id,{method:'POST',headers:{'X-Work':'1'}});
    if(r.ok)location.reload();else this.message.set('Demo account unavailable.');
  }
  chooseProfile(id:string){
    const p=this.work()?.workspaces.find(p=>p.id===id);
    this.settings.set(p?{...p}:null);
  }
  async saveProfile(p:Profile){
    this.busy.set(true);
    try{
      const r=await fetch('/api/workspace',{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},body:JSON.stringify(p)});
      if(!r.ok){this.message.set(r.status===409?'Another administrator made changes. Reload settings.':'Check workspace access, organization, name and email.');return;}
      this.settings.set(await r.json());await this.refresh();
      this.message.set('Workspace settings saved.');
    }finally{this.busy.set(false);}
  }
  get tabs(){
    const tabs=['Products','Teams','Projects','Discussions','Knowledge','Timesheets','Organization','Quarterly reviews','Objectives','Meetings','Roadmap','Dashboard','Executive','Portfolio','Delivery','Sprints','My Tasks','List','Board','Planning','Search','Calendar','Gantt','Capacity','Reports','Inbox','Workflow','Notifications','Profile'];
    if(this.managedTeams.length)tabs.push('Templates','Availability','Budgets','Weekly reports','Project controls');
    if(this.adminTeams.length) tabs.push('Administration');
    if(this.work()?.editable.length)tabs.push('Settings');
    return tabs;
  }
  async manage(path:string, payload:unknown){
    if(this.busy())return;
    this.busy.set(true);
    try{
      const r=await fetch('/api/'+path,{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},body:JSON.stringify(payload)});
      if(!r.ok){
        this.message.set(r.status===409 ? (path==='members'?'Already a member of this team.':'Membership changed. Refresh and retry.'):'Could not save. Check the fields and your access.');
        return;
      }
      if(path==='teams'){this.adminTeam=(await r.json()).id;this.teamName='';}
      this.memberName='';this.subject='';this.search='';this.accessRole='Member';
      await this.refresh();
      if(this.work())this.message.set('Changes saved.');
    }catch{this.message.set('Connection interrupted. Refresh before retrying.');}
    finally{this.busy.set(false);}
  }
  updateMember(m:Person,role:string,active:boolean){
    if(active!==m.active&&!confirm((active?'Restore':'Suspend')+' team access for '+m.name+'?'))return;
    void this.manage('members/'+m.id+'/access',{role,active,previousRole:m.role,previousActive:m.active});
  }
  @ViewChild('drawer') set drawer(el:ElementRef<HTMLDialogElement>|undefined) {
    if(el && !el.nativeElement.open) el.nativeElement.showModal();
  }
  live=signal(false);
  private hub=new HubConnectionBuilder().withUrl('/live/inbox').withAutomaticReconnect().build();
  private sequence=0;
  private async connect(){
    if(!this.work() || this.hub.state!==HubConnectionState.Disconnected)return;
    try{await this.hub.start(); this.live.set(true); await this.refresh(true);}
    catch{this.live.set(false);}
  }
  jump(id:string){document.getElementById(id)?.scrollIntoView({block:'start'});}
  stageCount(stage:string){return this.work()?.tickets.filter(t=>t.status===stage).length??0;}
  get urgent(){
    const w=this.work();
    return w?.tickets.filter(t=>t.status!=='Done' && (t.blocker || (t.due && t.due<=w.today)))
      .sort((a,b)=>(a.due||'9999').localeCompare(b.due||'9999')).slice(0,8)??[];
  }
  count(metric:string){
    const w=this.work();
    return w?.tickets.filter(t=>metric==='Done'?t.status==='Done':t.status!=='Done'&&
      (metric==='Open'||(metric==='Blocked'&&!!t.blocker)||(metric==='Overdue'&&!!t.due&&t.due<w.today)
        ||(metric==='Unassigned'&&!t.assignee))).length??0;
  }
  drill(metric:string){
    this.owner=this.reportTeam=this.reportProduct=this.reportProject=this.reportPlan='';
    this.metric=metric; this.view='Reports';
  }
  dragging=signal<Ticket|null>(null);
  canMove(t:Ticket){
    return !this.archived && (this.lead || (this.role==='Member' && !!t.assignee && !!this.work()?.mine.includes(t.assignee)));
  }
  scrollBoard(e:DragEvent){
    if(!this.dragging())return;
    const board=e.currentTarget as HTMLElement;
    const rect=board.getBoundingClientRect();
    if(e.clientX<rect.left+48) board.scrollLeft-=36;
    else if(e.clientX>rect.right-48) board.scrollLeft+=36;
  }
  startDrag(e:DragEvent,t:Ticket){
    if(!this.canMove(t)){e.preventDefault();return;}
    this.dragging.set(t);
    e.dataTransfer?.setData('text/plain',t.id!);
  }
  target(stage:string){
    const t=this.dragging();
    return !!t && stage!==t.status && this.transitions(t.status).includes(stage);
  }
  async drop(e:DragEvent,stage:string){
    e.preventDefault();
    const t=this.dragging(), allowed=this.target(stage);
    this.dragging.set(null);
    if(!t || !this.canMove(t) || t.status===stage)return;
    if(!allowed){this.message.set('This move is outside the team workflow.');return;}
    if(!t.assignee || (stage==='Done' && t.blocker) ||
       this.requiresReason(t.status,stage)){
      void this.edit(t);
      if(this.draft)this.draft.status=stage;
      this.message.set(!t.assignee?'Choose an owner first.':t.blocker && stage==='Done'?'Resolve the blocker first.':'Enter the required transition reason.');
      return;
    }
    await this.post('tickets',{...t,status:stage,reason:null});
  }
  query=''; byTeam=''; byArea=''; byOwner=''; byStage=''; byPriority=''; from=''; through=''; blockedOnly=false;
  month=''; week=''; logDay=''; minutes:number|null=null; logId='';
  searchKind='';
  deadlineMode='';
  bulkIds=new Map<string,number>();
  bulkOwner='';
  bulkPriority='';
  bulkRunning=false;
  bulkResult=signal('');
  get bulkAllowed(){return this.managedTeams.some(t=>t.id===this.byTeam);}
  get candidates(){
    if(!this.bulkAllowed)return [];
    const areas=this.work()!.areas;
    return this.matches.filter(t=>t.id&&t.status!=='Done'&&
      !areas.some(a=>a.archived&&(a.id===t.areaId||a.id===areas.find(x=>x.id===t.areaId)?.productId)));
  }
  get picked(){
    return this.candidates.filter(t=>this.bulkIds.get(t.id!)===t.revision);
  }
  resetBatch(){
    this.bulkIds.clear();
    this.bulkOwner=this.bulkPriority='';
    this.bulkResult.set('');
  }
  togglePick(t:Ticket,on:boolean){
    if(on)this.bulkIds.set(t.id!,t.revision);
    else this.bulkIds.delete(t.id!);
  }
  get projection(){
    const c=this.capacity.find(row=>row.m.id===this.bulkOwner);
    if(!c)return null;
    const end=this.shift(this.week,6);
    const added=this.picked.filter(t=>t.assignee!==c.m.id&&t.due&&t.due>=this.week&&t.due<=end)
      .reduce((sum,t)=>sum+Math.max(0,(t.estimateMinutes??0)-this.spent(t)),0);
    return {load:c.load+added,limit:c.limit};
  }
  get teamBalance(){
    const rows=this.capacity;
    return (this.work()?.teams??[]).filter(team=>!this.byTeam||team.id===this.byTeam).map(team=>{
      const group=rows.filter(c=>c.m.teamId===team.id);
      return {team,spare:group.reduce((s,c)=>s+Math.max(0,(c.limit??0)-c.load),0),
        excess:group.reduce((s,c)=>s+Math.max(0,c.load-(c.limit??c.load)),0),
        unset:group.filter(c=>c.limit===undefined).length};
    });
  }
  balanceTeam(id:string){
    this.clearSearch();
    this.byTeam=id;
    this.from=this.week;
    this.through=this.shift(this.week,6);
    this.deadlineMode='Open';
    this.navigate('Search');
  }
  async applyBatch(){
    const tasks=this.picked, owner=this.bulkOwner, priority=this.bulkPriority;
    if(this.bulkRunning||!tasks.length||tasks.length!==this.bulkIds.size||(!owner&&!priority)||
       (owner&&!this.capacity.some(c=>c.m.id===owner)))return;
    if(!confirm(this.tr('Apply changes to selected tasks?')+' '+tasks.length))return;
    this.bulkRunning=true;
    const failed:string[]=[];
    try{
      for(const t of tasks){
        try{
          const r=await fetch('/api/tickets',{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},
            body:JSON.stringify({...t,assignee:owner||t.assignee,priority:priority||t.priority})});
          if(!r.ok)failed.push(t.title+' ('+r.status+')');
        }catch{failed.push(t.title+' (?)');}
      }
      this.resetBatch();
      await this.refresh();
      if(this.bulkAllowed&&this.byTeam===tasks[0].teamId)
        this.bulkResult.set(this.tr('Saved')+' '+(tasks.length-failed.length)+' / '+tasks.length+
          (failed.length?' · '+this.tr('Review before retrying')+' '+failed.join(', '):''));
    }finally{this.bulkRunning=false;}
  }
  get matches(){
    const w=this.work(), words=this.query.toLowerCase().trim().split(/\s+/);
    return w?.tickets.filter(t=>{
      const a=w.areas.find(x=>x.id===t.areaId);
      const text=[t.title,t.description,t.id,t.kind,t.blocker,...Object.values(JSON.parse(t.extras||"{}")),this.label(t),
        w.areas.find(x=>x.id===a?.productId)?.name,w.members.find(m=>m.id===t.assignee)?.name].join(' ').toLowerCase();
      return (!this.searchKind||t.kind===this.searchKind)
        && (!this.deadlineMode||(t.status!=='Done'&&(this.deadlineMode==='Open'||
          (this.deadlineMode==='Undated'?!t.due:this.deadlineMode==='Overdue'?t.due&&t.due<w!.today:t.due===w!.today))))
        && words.every(word=>text.includes(word)) && (!this.byTeam||t.teamId===this.byTeam)
        && (!this.byArea||t.areaId===this.byArea||a?.productId===this.byArea)
        && (!this.byOwner||(t.assignee??'none')===this.byOwner) && (!this.byStage||t.status===this.byStage)
        && (!this.byPriority||t.priority===this.byPriority) && (!this.blockedOnly||t.blocker)
        && (!this.from||(t.due&&t.due>=this.from)) && (!this.through||(t.due&&t.due<=this.through));
    }).sort((a,b)=>(a.due||'9999').localeCompare(b.due||'9999'))??[];
  }
  clearSearch(){
    this.resetBatch();
    this.searchKind=this.deadlineMode='';
    this.query=this.byTeam=this.byArea=this.byOwner=this.byStage=this.byPriority=this.from=this.through='';
    this.blockedOnly=false;
  }
  shift(day:string,n:number){
    const d=new Date(day+'T00:00:00Z');
    d.setUTCDate(d.getUTCDate()+n);
    return d.toISOString().slice(0,10);
  }
  monday(day:string){return this.shift(day,-((new Date(day+'T00:00:00Z').getUTCDay()+6)%7));}
  get days(){
    const start=this.month+'-01';
    const d=new Date(start+'T00:00:00Z');
    d.setUTCMonth(d.getUTCMonth()+1,0);
    return Array.from({length:d.getUTCDate()},(_,i)=>this.shift(start,i));
  }
  teamNameFor(id:string){return this.work()?.teams.find(t=>t.id===id)?.name;}
  weekday(day:string){return (new Date(day+'T00:00:00Z').getUTCDay()+6)%7+1;}
  get calendar(){
    const tickets=this.matches;
    return this.days.map(day=>({day,items:tickets.filter(t=>t.due===day)}));
  }
  get bars(){
    const days=this.days;
    return this.matches.filter(t=>t.due && t.due>=days[0] && (t.startDate||t.due)<=days[days.length-1])
      .map(t=>{
        const left=Math.max(0,days.indexOf(t.startDate||t.due!));
        const end=days.indexOf(t.due!);
        const predecessors=(t.requires??[]).map(id=>this.ticket(id)).filter((p):p is Ticket=>!!p);
        const conflict=predecessors.some(p=>p.status!=='Done'&&p.due&&p.due>(t.startDate||t.due!));
        return {t,predecessors,conflict,late:t.status!=='Done'&&t.due!<this.work()!.today,left:100*left/days.length,width:100*((end<0?days.length:end+1)-left)/days.length};
      });
  }
  entries(t:Ticket){return this.work()?.logs.filter(l=>l.ticketId===t.id)??[];}
  spent(t:Ticket){return this.entries(t).reduce((sum,l)=>sum+l.minutes,0);}
  hours(n:number){return +(n/60).toFixed(2);}
  rosterTeam='';
  rosterQuery='';
  get teamRoster(){
    const w=this.work()!,team=w.teams.find(t=>t.id===this.rosterTeam)??w.teams[0];
    if(!team)return null;
    const id=team.id,admin=this.adminTeams.some(t=>t.id===id);
    const manage=this.managedTeams.some(t=>t.id===id);
    const projects=this.controlAreas.filter(v=>v.t.id===id&&v.a.kind==='Project');
    const open=w.tickets.filter(t=>t.teamId===id&&t.status!=='Done');
    const rows=this.capacityFor(id).map(c=>{
      const bookings=w.reservations.filter(r=>r.teamId===id&&r.memberId===c.m.id&&r.monday===this.week);
      const reserved=bookings.reduce((total,r)=>total+r.minutes,0);
      const plans=projects.map(v=>({area:v.a,booking:bookings.find(r=>r.areaId===v.a.id)}));
      return {...c,reserved,plans,count:open.filter(t=>t.assignee===c.m.id).length};
    });
    const matches=(m:Person)=>m.name.toLowerCase().includes(this.rosterQuery.trim().toLowerCase());
    return {id,admin,manage,rows:rows.filter(c=>matches(c.m)),unassigned:open.filter(t=>!t.assignee).length,
      others:w.members.filter(m=>m.teamId===id&&(!m.active||m.role==='Viewer')&&matches(m)),
      over:rows.filter(c=>c.limit!=null&&c.load>c.limit).length};
  }
  rosterTasks(id:string,owner:string){
    this.clearSearch();this.byTeam=id;this.byOwner=owner;this.deadlineMode='Open';this.navigate('Search');
  }
  get capacity(){return this.capacityFor(this.byTeam);}
  availabilityRows=signal<Record<string,{day:string,minutes:number,kind:string}[]>>({});
  availabilityKey(memberId:string){return memberId+':'+this.week;}
  async loadAvailability(memberId:string){
    const week=this.week,key=this.availabilityKey(memberId);
    try{
      const response=await fetch('/api/availability/'+memberId+'?monday='+encodeURIComponent(week),{cache:'no-store'});
      if(!response.ok)throw new Error();
      const rows=await response.json();
      this.availabilityRows.update(old=>({...old,[key]:rows}));
    }catch{this.message.set('Unable to load resource availability.');}
  }
  availabilityDays(memberId:string){
    const rows=this.availabilityRows()[this.availabilityKey(memberId)];
    if(!rows)return [];
    return Array.from({length:7},(_,i)=>{
      const day=this.shift(this.week,i),row=rows.find(r=>r.day===day);
      return {day,minutes:row?.minutes??null,kind:row?.kind??'Working'};
    });
  }
  effectiveCapacity(memberId:string,baseline:number|undefined){
    const days=this.availabilityDays(memberId);
    // A complete seven-day schedule supersedes the weekly baseline; partial schedules do not.
    return days.length===7&&days.every(d=>d.minutes!==null)
      ?days.reduce((sum,d)=>sum+(d.minutes??0),0):baseline;
  }
  async saveAvailability(memberId:string,day:string,minutes:number,kind:string){
    if(this.busy())return;
    this.busy.set(true);
    try{
      const response=await fetch('/api/availability',{method:'POST',headers:{'Content-Type':'application/json','X-Work':'1'},
        body:JSON.stringify({memberId,day,minutes,kind})});
      if(!response.ok)throw new Error();
      await this.loadAvailability(memberId);
    }catch{this.message.set('Unable to save resource availability.');}
    finally{this.busy.set(false);}
  }
  resourceProjectLoad(memberId:string){
    const w=this.work()!,end=this.shift(this.week,6);
    const member=w.members.find(m=>m.id===memberId);
    if(!member)return [];
    const tasks=w.tickets.filter(t=>t.teamId===member.teamId&&t.assignee===memberId);
    // Include only scoped areas; reservations and actual effort remain separate from forecast load.
    const rows=w.areas.filter(a=>a.teams.includes(member.teamId)).map(a=>{
      const items=tasks.filter(t=>t.areaId===a.id&&t.status!=='Done'&&t.due&&t.due>=this.week&&t.due<=end);
      const remaining=items.reduce((n,t)=>n+Math.max(0,(t.estimateMinutes??0)-this.spent(t)),0);
      const ids=new Set(w.tickets.filter(t=>t.teamId===member.teamId&&t.areaId===a.id).map(t=>t.id));
      const logged=w.logs.filter(l=>l.memberId===memberId&&ids.has(l.ticketId)&&l.day>=this.week&&l.day<=end).reduce((n,l)=>n+l.minutes,0);
      const reserved=w.reservations.filter(r=>r.teamId===member.teamId&&r.memberId===memberId&&r.areaId===a.id&&r.monday===this.week).reduce((n,r)=>n+r.minutes,0);
      return {id:a.id,name:a.name,remaining,logged,reserved,total:remaining+logged,variance:remaining+logged-reserved,unknown:items.filter(t=>t.estimateMinutes==null||t.estimateMinutes<=0).length};
    });
    return rows.filter(r=>r.total||r.unknown||r.reserved).sort((a,b)=>b.total-a.total||a.name.localeCompare(b.name));
  }
  resourceReservationSummary(memberId:string){
    const w=this.work()!,member=w.members.find(m=>m.id===memberId);
    const limit=this.effectiveCapacity(memberId,w.allocations.find(a=>a.memberId===memberId&&a.monday===this.week)?.minutes);
    const reserved=w.reservations.filter(r=>r.memberId===memberId&&r.teamId===member?.teamId&&r.monday===this.week).reduce((n,r)=>n+r.minutes,0);
    return {reserved,limit,available:limit===undefined?null:Math.max(0,limit-reserved),over:limit!==undefined&&reserved>limit,excess:limit===undefined?0:Math.max(0,reserved-limit)};
  }
  capacityFor(teamId:string){
    const w=this.work()!, end=this.shift(this.week,6);
    return w.members.filter(m=>m.active && m.role!=='Viewer' && (!teamId||teamId===m.teamId))
      .map(m=>{
        const open=w.tickets.filter(t=>t.status!=='Done'&&t.assignee===m.id);
        const due=open.filter(t=>t.due&&t.due>=this.week&&t.due<=end);
        const remaining=due.reduce((n,t)=>n+Math.max(0,(t.estimateMinutes??0)-this.spent(t)),0);
        const logged=w.logs.filter(l=>l.memberId===m.id&&l.day>=this.week&&l.day<=end).reduce((n,l)=>n+l.minutes,0);
        const baseline=w.allocations.find(a=>a.memberId===m.id&&a.monday===this.week)?.minutes;
        const limit=this.effectiveCapacity(m.id,baseline);
        return {m,due,team:w.teams.find(t=>t.id===m.teamId)?.name,remaining,logged,limit,baseline,
          load:remaining+logged,missing:open.filter(t=>!t.due||!t.estimateMinutes).length,
          admin:w.members.some(p=>p.teamId===m.teamId&&w.mine.includes(p.id)&&['Admin','Lead'].includes(p.role))};
      });
  }
  async record(t:Ticket){
    if(this.busy())return;
    this.busy.set(true);
    try{
      const r=await fetch('/api/time',{method:'POST',headers:{'Content-Type':'application/json','X-Work':'1'},
        body:JSON.stringify({id:this.logId,ticketId:t.id,day:this.logDay,minutes:this.minutes})});
      if(!r.ok){this.message.set('Check the date, daily total and task access.');return;}
      this.logId=crypto.randomUUID();this.minutes=null;await this.refresh();
    }catch{this.message.set('Unable to confirm entry. Retry without changing the values.');}
    finally{this.busy.set(false);}
  }
  viewName=''; fieldName=''; fieldKind='Text';
  get fields(){return this.work()?.fields.filter(f=>f.teamId===this.team)??[];}
  get rules(){return this.work()?.rules.find(r=>r.id===this.team);}
  get linked(){return this.work()?.tickets.filter(t=>t.teamId===this.team && t.id!==this.draft?.id)??[];}
  dependents(id:string){return this.linked.filter(t=>t.requires?.includes(id));}
  extra(t:Ticket,key:string){return JSON.parse(t.extras||'{}')[key]??'';}
  setExtra(t:Ticket,key:string,value:unknown){
    const data=JSON.parse(t.extras||'{}');
    if(value==null||value==='')delete data[key];else data[key]=String(value);
    t.extras=JSON.stringify(data);
  }
  saveView(){
    const {query,byTeam,byArea,byOwner,byStage,byPriority,from,through,blockedOnly,month,view}=this;
    void this.post('views',{name:this.viewName.trim(),filters:JSON.stringify({
      query,byTeam,byArea,byOwner,byStage,byPriority,from,through,blockedOnly,month,view,searchKind:this.searchKind,deadlineMode:this.deadlineMode})});
  }
  restoreView(filters:string){
    const x=JSON.parse(filters);
    this.resetBatch();
    this.searchKind=['Task','Bug'].includes(x.searchKind)?x.searchKind:'';
    this.deadlineMode=['Open','Overdue','Due today','Undated'].includes(x.deadlineMode)?x.deadlineMode:'';
    for(const key of ['query','byTeam','byArea','byOwner','byStage','byPriority','from','through'] as const)
      this[key]=typeof x[key]==='string'?x[key]:'';
    this.blockedOnly=x.blockedOnly===true;
    if(/^[0-9]{4}-(0[1-9]|1[012])$/.test(x.month))this.month=x.month;
    this.view=['Search','Calendar','Gantt'].includes(x.view)?x.view:'Search';
  }
  async exportRows(format:string,executive=false){
    this.busy.set(true);
    try{
      const r=await fetch('/api/work',{cache:'no-store'});
      if(!r.ok)throw new Error();
      const w:Work=await r.json();
      this.work.set(w);
      if(executive){
        const team=this.portfolioTeam?w.teams.find(t=>t.id===this.portfolioTeam)?.name:this.tr('All teams');
        if(!team)throw new Error();
        const {download}=await import('./export');
        const rows=this.visibleAreas.map(p=>[p.a.name,this.tr(p.a.kind),this.tr(this.health(p)),
          p.done+' / '+p.total,String(p.late),String(p.blocked),String(p.risks),String(p.issues)]);
        await download(format,[this.tr('Portfolio overview'),team,this.tr(this.healthFilter),w.today].join(' · '),
          [['Product or project','Type','Health','Completed','Overdue','Blocked','Open risks','Open issues'].map(k=>this.tr(k)),...rows],
          'Portfolio-'+w.today);
        return;
      }
      const items=this.results;
      const rows=items.map(t=>[t.title,this.label(t),w.members.find(m=>m.id===t.assignee)?.name??'Unassigned',
        t.status,t.priority,t.due??'',String(t.estimateMinutes??''),String(this.spent(t))]);
      const {download}=await import('./export');
      await download(format,this.metric+' · '+items.length+' tasks · '+w.today,
        [['Task','Team / Area','Owner','Status','Priority','Due','Est. min','Actual min'],...rows]);
    }catch{this.message.set('Could not export the report. Refresh and try again.');}
    finally{this.busy.set(false);}
  }
  entry:Delivery|null=null;
  code=signal<{title:string;url:string;state:string}[]>([]);
  trend=signal<SprintResult[]>([]);
  trendId=''; trendTeam=''; portfolioTeam='';
  channel='General';
  focusThread='';
  bodyText='';
  replyText='';
  replying='';
  sendingPost=false;
  pageFile:File|null=null;
  savingPage=false;
  private dashboardKey='';
  private dashboardRevision=-1;
  dashboardDirty=false;
  async syncPanels(){
    if(this.busy())return;
    this.busy.set(true);
    try{
      const r=await fetch('/api/dashboard',{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},
        body:JSON.stringify({...this.panels,revision:this.dashboardRevision})});
      if(!r.ok){
        this.message.set(r.status===409?'Dashboard changed elsewhere. Reload before editing.':'Could not save dashboard.');
        return;
      }
      this.dashboardDirty=false;
      await this.refresh();
      this.message.set('Dashboard saved to your account.');
    }catch{this.message.set('Could not save dashboard.');}
    finally{this.busy.set(false);}
  }
  panels={queues:true,links:true,deadlines:true,days:3};
  settingsUnavailable=false;
  loadPanels(w:Work){
    const key='work.dashboard.v1.'+JSON.stringify([...w.mine].sort());
    const revision=w.dashboard?.revision??0;
    if(key===this.dashboardKey&&(this.dashboardDirty||revision===this.dashboardRevision))return;
    this.dashboardDirty=false;
    this.dashboardRevision=revision;
    this.dashboardKey=key;
    this.panels={queues:true,links:true,deadlines:true,days:3};
    this.settingsUnavailable=false;
    if(w.dashboard){
      const {queues,links,deadlines,days}=w.dashboard;
      this.panels={queues,links,deadlines,days};
      return;
    }
    try{
      const p=JSON.parse(localStorage.getItem(key)??'null');
      if(p)this.panels={queues:p.queues!==false,links:p.links!==false,deadlines:p.deadlines!==false,
        days:[0,1,3,7].includes(p.days)?p.days:3};
    }catch{this.settingsUnavailable=true;}
  }
  savePanels(){
    this.dashboardDirty=true;
    if(this.dashboardRevision>0)return;
    try{
      localStorage.setItem(this.dashboardKey,JSON.stringify(this.panels));
      this.settingsUnavailable=false;
    }catch{this.settingsUnavailable=true;}
  }
  get reminders(){
    const w=this.work()!, end=this.shift(w.today,this.panels.days);
    return w.tickets.filter(t=>t.assignee&&w.mine.includes(t.assignee)&&t.status!=='Done'&&t.due&&t.due<=end)
      .sort((a,b)=>a.due!.localeCompare(b.due!));
  }
  get crossAreaLinks(){
    const tasks=this.work()!.tickets;
    const byId=new Map(tasks.map(t=>[t.id,t]));
    return tasks.filter(t=>t.status!=='Done').flatMap(task=>
      (task.requires??[]).flatMap(id=>{
        const prerequisite=byId.get(id);
        return prerequisite&&prerequisite.teamId===task.teamId&&prerequisite.areaId!==task.areaId&&prerequisite.status!=='Done'
          ?[{task,prerequisite}]:[];
      }));
  }
  get dueNotices(){return this.work()?.notices.filter(n=>n.day<=this.work()!.today)??[];}
  get discussionMode(){return this.work()?.threadSettings.find(s=>s.id===this.me?.id)?.mode??'Replies';}
  get localPosts(){return this.work()!.posts.filter(p=>p.teamId===this.team&&p.areaId===this.area);}
  get channels(){return [...new Set(['General',...this.localPosts.map(p=>p.channel)])];}
  get threads(){return this.localPosts.filter(p=>!p.parentId&&p.channel===this.channel.trim()&&(!this.focusThread||p.id===this.focusThread)).reverse();}
  postById(id:string){return this.work()!.posts.find(p=>p.id===id);}
  resetThread(){this.channel='General';this.focusThread=this.replying=this.replyText=this.bodyText='';}
  async publishDiscussion(parentId:string|null){
    if(this.sendingPost)return;
    this.sendingPost=true;
    try{await this.post('discussions',{teamId:this.team,areaId:this.area,channel:this.channel,
      body:parentId?this.replyText:this.bodyText,parentId});}finally{this.sendingPost=false;}
  }
  openDiscussion(p:Discussion){
    this.navigate('Discussions');this.team=p.teamId;this.area=p.areaId;this.sprint='';
    this.channel=p.channel;this.focusThread=p.parentId||p.id;
  }
  get resultCount(){
    if(this.view!=='Search'||!this.query.trim())return this.matches.length;
    const extra=this.globalResults;
    return this.matches.length+extra.areas.length+extra.pages.length+extra.posts.length;
  }
  get globalResults(){
    const w=this.work()!, words=this.query.toLowerCase().trim().split(/\s+/);
    const matches=(s:string)=>words.every(word=>s.toLowerCase().includes(word));
    const areas=w.areas.filter(a=>(!this.byTeam||a.teams.includes(this.byTeam))&&
      (!this.byArea||a.id===this.byArea||a.productId===this.byArea));
    const visible=(p:{teamId:string;areaId:string})=>(!this.byTeam||p.teamId===this.byTeam)&&areas.some(a=>a.id===p.areaId);
    const latest=new Map<string,PageNote>();
    for(const p of w.pages)if(visible(p)&&p.revision>(latest.get(p.pageId!)?.revision??0))latest.set(p.pageId!,p);
    return {areas:areas.filter(a=>matches(a.name)),
      pages:[...latest.values()].filter(p=>matches([p.title,p.body,p.filename].join(' '))),
      posts:w.posts.filter(p=>visible(p)&&matches(p.channel+' '+p.body))};
  }
  openPage(p:PageNote){
    this.navigate('Knowledge');this.team=p.teamId;this.area=p.areaId;this.sprint='';this.noteSearch=p.title;
  }
  formatPage(text:string){
    const safe=text.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
    return safe.split('\n').map(line=>{
      const s=line.replace(/\*\*([^*]+)\*\*/g,'<strong>$1</strong>').replace(/_([^_]+)_/g,'<em>$1</em>')
        .replace(/`([^`]+)`/g,'<code>$1</code>');
      if(s.startsWith('## '))return '<h4>'+s.slice(3)+'</h4>';
      if(s.startsWith('- '))return '• '+s.slice(2);
      return s;
    }).join('<br>');
  }
  wrapPage(p:PageNote,field:HTMLTextAreaElement,start:string,end=''){
    const a=field.selectionStart,b=field.selectionEnd;
    p.formatted=true;
    field.setRangeText(start+field.value.slice(a,b)+end,a,b,'end');
    p.body=field.value;field.focus();field.setSelectionRange(a+start.length,b+start.length);
  }
  async savePage(p:PageNote){
    if(this.savingPage)return;
    const file=this.pageFile;
    if(file&&(!file.size||file.size>2097152)){this.message.set('Choose a file up to 2 MiB.');return;}
    this.savingPage=true;
    try{
      let upload:string|undefined;
      if(file){
        const bytes=new Uint8Array(await file.arrayBuffer());
        let data='';
        for(let i=0;i<bytes.length;i+=8192)data+=String.fromCharCode(...bytes.subarray(i,i+8192));
        upload=btoa(data);
      }
      await this.post('knowledge',{...p,filename:file?.name,upload});
    }finally{this.savingPage=false;}
  }
  revisions=signal<Record<string,PageNote[]>>({});
  private historyEpoch=0;
  private clearRevisions(){this.historyEpoch++;this.revisions.set({});}
  async older(p:PageNote){
    const id=p.pageId!,epoch=this.historyEpoch,rows=this.revisions()[id]??[];
    const before=rows.at(-1)?.revision??p.revision;
    try{
      const r=await fetch('/api/knowledge/'+id+'/history?before='+before);
      if(!r.ok)throw new Error();
      const batch:PageNote[]=await r.json();
      if(epoch!==this.historyEpoch||this.work()?.pages.find(v=>v.pageId===id)?.revision!==p.revision)return;
      this.revisions.update(prev=>({...prev,[id]:[...rows,...batch]}));
    }catch{if(epoch===this.historyEpoch)this.message.set('Unable to connect.');}
  }
  noteDraft:PageNote|null=null;
  noteSearch='';
  kitDraft:ProjectKit|null=null;
  launchProduct:string|null=null;
  get pages(){
    const latest=new Map<string,PageNote>();
    for(const p of this.work()!.pages){
      if(p.teamId===this.team&&p.areaId===this.area&&p.revision>(latest.get(p.pageId!)?.revision??0))latest.set(p.pageId!,p);
    }
    return [...latest.values()].filter(p=>(p.title+' '+p.body).toLowerCase().includes(this.noteSearch.trim().toLowerCase()));
  }
  editPage(p?:PageNote){
    this.pageFile=null;
    this.noteDraft=p?{...p}:{teamId:this.team,areaId:this.area,title:'',body:'',revision:0};
  }
  get kits(){return this.work()!.kits.filter(k=>k.teamId===this.team);}
  moveStep(k:ProjectKit,index:number,offset:number){
    const to=index+offset;
    if(to>=0&&to<k.steps.length)k.steps.splice(to,0,k.steps.splice(index,1)[0]);
  }
  checklist(body:string){
    return body.split(/\r?\n/).flatMap((line,index)=>{
      const match=line.match(/^[ \t]*- \[([ xX])\][ \t]+(\S.*)\r?$/);
      return match?[{index,done:match[1]!==' ',text:match[2]}]:[];
    });
  }
  toggleItem(t:Ticket,index:number,done:boolean){
    const lines=t.description.split('\n');
    lines[index]=lines[index].replace(/\[[ xX]\]/,done?'[x]':'[ ]');
    t.description=lines.join('\n');
  }
  appendStep(k:Card,input:HTMLInputElement){
    if(!input.value.trim())return;
    const body=this.addItem(k.body,input.value);
    if(body.length>4000){this.message.set('Template description exceeds 4000 characters.');return;}
    k.body=body;
    input.value='';
  }
  addItem(body:string,value:string){
    return body+(body&&!body.endsWith('\n')?'\n':'')+'- [ ] '+value.trim();
  }
  nextOccurrence(id:string){return this.work()?.tickets.find(t=>t.previousId===id);}
  kitName(id:string){return this.templates.find(t=>t.id===id)?.name;}
  editKit(k?:ProjectKit){
    this.kitDraft=k?structuredClone(k):{teamId:this.team,name:'',steps:[],sequential:true,revision:0};
  }
  get poolRows(){
    const w=this.work()!;
    return w.pools.map(ids=>{
      const entries=w.members.filter(m=>ids.includes(m.id)).map(m=>{
        const capacity=w.allocations.find(a=>a.memberId===m.id&&a.monday===this.week)?.minutes;
        const bookings=w.reservations.filter(r=>r.memberId===m.id&&r.monday===this.week&&r.minutes>0);
        return {m,capacity,bookings,minutes:bookings.reduce((sum,b)=>sum+b.minutes,0)};
      });
      const minutes=entries.reduce((sum,e)=>sum+e.minutes,0);
      const capacity=entries.reduce((sum,e)=>sum+(e.capacity??0),0);
      return {entries,minutes,capacity,missing:entries.some(e=>e.capacity==null),
        over:entries.some(e=>e.capacity!=null&&e.capacity<e.minutes)};
    }).filter(p=>p.entries.length>1);
  }
  reportMonday='';
  get reportWeeks(){return [...new Set(this.work()!.briefs.map(b=>b.monday))];}
  get selectedBriefs(){return this.work()!.briefs.filter(b=>b.monday===(this.reportMonday||this.reportWeeks[0]));}
  controlKey='';
  get controlAreas(){
    const w=this.work()!;
    return this.managedTeams.flatMap(t=>w.areas.filter(a=>a.teams.includes(t.id)&&!a.archived&&
      !w.areas.some(p=>p.id===a.productId&&p.archived)).map(a=>({t,a,key:t.id+a.id})));
  }
  get controls(){
    const w=this.work()!, options=this.controlAreas;
    const selected=options.find(v=>v.key===this.controlKey)??options[0];
    if(!selected)return [];
    const {t,a,key}=selected;
    const match=(r:{teamId:string;areaId:string})=>r.teamId===t.id&&r.areaId===a.id;
    const budget=w.budgets.find(match), plan=w.forecasts.find(match);
    const expenses=w.expenses.filter(match);
    const other=expenses.reduce((sum,e)=>sum+(e.voidReason||e.state!=='Approved'?0:e.amount),0);
    const labor=w.charges.filter(match).reduce((sum,c)=>sum+c.cost,0);
    const actual=Math.round((labor+other)*100)/100;
    const baseline=plan?plan.originalLabor+plan.originalOther:0;
    const current=(budget?.amount??0)+(plan?.other??0);
    const staff=w.members.filter(m=>m.teamId===t.id&&m.active&&m.role!=='Viewer').map(m=>{
      const cap=w.allocations.find(l=>l.memberId===m.id&&l.monday===this.week)?.minutes;
      const bookings=w.reservations.filter(r=>r.memberId===m.id&&r.monday===this.week);
      const own=bookings.find(match), committed=bookings.reduce((sum,r)=>sum+r.minutes,0);
      const projects=bookings.filter(r=>r.minutes>0);
      return {m,cap,committed,own,projects,free:cap==null?null:cap-committed};
    });
    const open=w.tickets.filter(r=>match(r)&&r.status!=='Done');
    const risks=w.deliveries.filter(r=>match(r)&&r.kind==='Risk'&&r.state!=='Resolved');
    const warnings:{label:string;points:number}[]=[];
    const warn=(label:string,points:number)=>warnings.push({label,points});
    if(plan&&actual>current)warn('Over budget',30);
    else if(plan&&current>0&&actual*100>=current*plan.warningPercent&&open.length)warn('Budget warning threshold reached',15);
    if(plan&&(Date.parse(plan.finish)-Date.parse(plan.originalFinish)>plan.graceDays*86400000||(open.length&&Date.parse(w.today)-Date.parse(plan.finish)>plan.graceDays*86400000)))warn('Schedule slipping',20);
    if(open.some(r=>r.due&&r.due<w.today))warn('Overdue tasks',15);
    if(open.some(r=>r.blocker||this.waiting(r)))warn('Blocked tasks',15);
    if(risks.length)warn('Open risks',10);
    if(w.deliveries.some(r=>match(r)&&r.kind==='Release'&&r.state!=='Released'&&r.target&&r.target<w.today))
      warn('Overdue release',10);
    if(w.deliveries.some(r=>match(r)&&r.kind==='Issue'&&r.state!=='Resolved'&&r.severity==='Critical'))
      warn('Unresolved critical issue',15);
    if(staff.some(r=>r.own?.minutes&&r.free!=null&&r.free<0))warn('Over capacity',10);
    if(staff.some(r=>r.own?.minutes&&r.cap==null))warn('Capacity unset',0);
    const conflicts=staff.filter(s=>s.projects.length>1&&s.free!=null&&s.free<0);
    const score=Math.max(0,100-warnings.reduce((sum,v)=>sum+v.points,0));
    const usable=staff.reduce((sum,s)=>sum+Math.max(0,(s.own?.minutes??0)+Math.min(0,s.free??-s.committed)),0);
    const remaining=open.reduce((sum,r)=>sum+Math.max(0,(r.estimateMinutes??0)-this.spent(r)),0);
    const missing=open.filter(r=>!r.estimateMinutes||this.spent(r)>=r.estimateMinutes).length;
    const start=this.week<w.today?this.shift(this.monday(w.today),7):this.week;
    const weeks=usable&&!missing&&remaining?Math.ceil(remaining/usable):0;
    const projected=weeks&&weeks<=5200?this.shift(start,weeks*7-1):null;
    const forecast={usable,remaining,missing,start,weeks,projected,
      variance:projected&&plan?this.dayDelta(projected,plan.originalFinish):null,
      beyond:plan?open.filter(r=>r.due&&r.due>plan.finish):[]};
    return [{forecast,key,t,a,plan,budget,expenses,staff,conflicts,labor,other,actual,baseline,current,score,warnings,
      days:plan?Math.round((Date.parse(plan.finish)-Date.parse(plan.originalFinish))/86400000):0}];
  }
  control(action:string,fields:object){
    const c=this.controls[0];
    if(c)void this.post('controls',{teamId:c.t.id,areaId:c.a.id,action,...fields});
  }
  budgetDraft:Budget|null=null;
  costTeam='';
  get managedTeams(){
    const w=this.work();
    return w?.teams.filter(t=>w.members.some(m=>w.mine.includes(m.id)&&m.teamId===t.id&&['Admin','Lead'].includes(m.role)))??[];
  }
  get sheetRows(){
    const w=this.work()!,end=this.shift(this.week,6);
    return this.people.filter(m=>m.id===this.me?.id||this.lead).map(m=>{
      const logs=w.logs.filter(l=>l.memberId===m.id&&l.day>=this.week&&l.day<=end);
      const sheet=w.sheets.find(s=>s.memberId===m.id&&s.monday===this.week);
      return {m,logs,sheet,total:logs.reduce((n,l)=>n+l.minutes,0)};
    }).filter(r=>r.total||r.m.id===this.me?.id);
  }
  sendSheet(memberId:string,revision:number,action:string,note=''){
    if(action==='Return'&&!note.trim()){this.message.set('Enter a transition reason.');return;}
    void this.post('sheets',{teamId:this.team,memberId,monday:this.week,revision,action,note});
  }
  get labor(){
    const w=this.work()!,teams=this.managedTeams.filter(t=>!this.costTeam||this.costTeam===t.id);
    const rows=teams.flatMap(t=>w.areas.filter(a=>a.teams.includes(t.id)).map(a=>{
      const b=w.budgets.find(b=>b.teamId===t.id&&b.areaId===a.id);
      const charges=w.charges.filter(c=>c.teamId===t.id&&c.areaId===a.id);
      const spent=charges.reduce((n,c)=>n+c.cost,0);
      return {t,a,b,spent,minutes:charges.reduce((n,c)=>n+c.minutes,0)};
    }));
    const total=rows.reduce((n,r)=>n+(r.b?.amount??0),0),spent=rows.reduce((n,r)=>n+r.spent,0);
    const members=w.members.filter(m=>teams.some(t=>t.id===m.teamId)&&m.role!=='Viewer');
    const end=this.shift(this.week,6);
    const staff=members.map(m=>{
      const capacity=w.allocations.find(a=>a.memberId===m.id&&a.monday===this.week)?.minutes;
      const minutes=w.logs.filter(l=>l.memberId===m.id&&l.day>=this.week&&l.day<=end).reduce((n,l)=>n+l.minutes,0);
      const sheet=w.sheets.find(s=>s.memberId===m.id&&s.monday===this.week&&s.state==='Approved');
      const cost=sheet?w.charges.filter(c=>c.sheetId===sheet.id).reduce((sum,c)=>sum+c.cost,0):null;
      return {m,capacity,minutes,cost};
    }).filter(r=>r.m.active||r.minutes);
    const capacity=staff.reduce((n,r)=>n+(r.capacity??0),0);
    const logged=staff.reduce((n,r)=>n+r.minutes,0);
    const measured=staff.filter(r=>r.capacity!=null).reduce((n,r)=>n+r.minutes,0);
    return {rows,total,spent,staff,logged,capacity,utilization:capacity?Math.round(100*measured/capacity)+'%':'—'};
  }
  setBudget(teamId:string,areaId:string,b?:Budget){
    this.budgetDraft=b?{...b}:{teamId,areaId,amount:0,rate:0,revision:0};
  }
  money(v:number){return v.toLocaleString('en-US',{minimumFractionDigits:2,maximumFractionDigits:2});}
  departmentName='';
  placement:Placement|null=null;
  year=new Date().getUTCFullYear();
  quarter=Math.floor(new Date().getUTCMonth()/3)+1;
  reviewTeam='';
  get workspaceId(){return this.work()?.teams.find(t=>t.id===this.team)?.workspace;}
  get departments(){return this.work()!.departments.filter(d=>d.workspace===this.workspaceId);}
  placementFor(id:string){return this.work()!.placements.find(p=>p.id===id);}
  departmentFor(id:string){return this.work()!.departments.find(d=>d.id===this.placementFor(id)?.departmentId)?.name;}
  reportingTeamName(id?:string|null){return this.work()!.teams.find(t=>t.id===id)?.name;}
  editPlacement(id:string){
    this.placement={...this.placementFor(id)??{id,departmentId:'',parentId:null,revision:0}};
  }
  goalName(id:string){return this.work()!.objectives.find(o=>o.id===id)?.title;}
  parentGoals(g:Objective){
    const w=this.work()!;
    return w.objectives.filter(o=>o.state==='Approved'&&w.teams.some(t=>t.id===o.teamId&&t.workspace===this.workspaceId)
      &&(g.level==='Department'?o.level==='Company':o.level==='Department'&&
      this.placementFor(o.teamId)?.departmentId===this.placementFor(this.team)?.departmentId));
  }
  doneCount(o:Objective){return o.tasks.filter(id=>this.ticket(id)?.status==='Done').length;}
  get reviews(){
    const w=this.work()!, month=(this.quarter-1)*3+1;
    const begin=String(this.year)+'-'+String(month).padStart(2,'0')+'-01';
    const end=String(this.quarter===4?this.year+1:this.year)+'-'+String(this.quarter===4?1:month+3).padStart(2,'0')+'-01';
    return w.objectives.filter(o=>o.state==='Approved'&&o.start<end&&o.end>=begin&&(!this.reviewTeam||this.reviewTeam===o.teamId))
      .map(o=>({o,can:w.members.some(m=>m.teamId===o.teamId&&w.mine.includes(m.id)&&['Admin','Lead'].includes(m.role)),
        saved:w.quarters.find(r=>r.year===this.year&&r.quarter===this.quarter&&r.objectiveId===o.id)}));
  }
  get reviewed(){return this.reviews.filter(r=>r.saved);}
  get quarterMean(){return this.reviewed.length?Math.floor(this.reviewed.reduce((sum,r)=>sum+r.saved!.score,0)/this.reviewed.length)+'%':'—';}
  downloadQuarter(){
    const rows=[['Year','Quarter','Team','Department','Level','Objective','Live %','Reviewed %','Notes','Recorded UTC'],
      ...this.reviews.map(({o,saved})=>[this.year,this.quarter,this.reportingTeamName(o.teamId),this.departmentFor(o.teamId),o.level,o.title,
        this.percent(o),saved?.score,saved?.notes,saved?.at])];
    const data=rows.map(row=>row.map(v=>{
      const s=String(v??'').replaceAll('"','""');
      return '"'+(/^\s*[=+@-]/.test(s)?"'":"")+s+'"';
    }).join(',')).join('\r\n');
    const a=document.createElement('a');
    a.href=URL.createObjectURL(new Blob(['\uFEFF'+data],{type:'text/csv;charset=utf-8'}));
    a.download='reviews-'+this.year+'-Q'+this.quarter+'.csv';a.click();
    setTimeout(()=>URL.revokeObjectURL(a.href),1000);
  }
  goal:Objective|null=null;
  savingGoal=false;
  get objectivePeople(){return this.people.filter(p=>p.active&&p.role!=='Viewer');}
  get objectiveTasks(){return this.work()!.tickets.filter(t=>t.teamId===this.team);}
  get objectives(){return this.work()!.objectives.filter(o=>o.teamId===this.team);}
  startGoal(o?:Objective){
    const today=this.work()!.today;
    this.goal=o?structuredClone(o):{weight:1,rollup:false,level:'Team',parentId:null,automatic:false,teamId:this.team,title:'',owner:this.me!.id,start:today,end:this.shift(today,89),
      areas:[],tasks:[],results:[''],baselines:[0],targets:[100],values:[0],reviewers:[],
      state:'Draft',feedback:'',step:0,revision:0};
  }
  addResult(o:Objective){
    o.results.push('');o.baselines.push(0);o.targets.push(100);o.values.push(0);
  }
  removeResult(o:Objective,i:number){
    for(const list of [o.results,o.baselines,o.targets,o.values])list.splice(i,1);
  }
  score(o:Objective){
    if(o.rollup)return o.aggregate??0;
    if(o.automatic)return 100*this.doneCount(o)/o.tasks.length;
    return o.results.reduce((sum,_,i)=>sum+Math.max(0,Math.min(1,
      (o.values[i]-o.baselines[i])/(o.targets[i]-o.baselines[i]))),0)*100/o.results.length;
  }
  get performance(){
    const w=this.work()!, all=w.objectives.filter(o=>!this.portfolioTeam||o.teamId===this.portfolioTeam);
    const active=all.filter(o=>o.state==='Approved');
    return {active,pending:all.filter(o=>o.state==='Pending').length,
      late:active.filter(o=>o.end<w.today&&this.score(o)<100).length,
      average:active.length?Math.floor(active.reduce((n,o)=>n+this.score(o),0)/active.length):null};
  }
  percent(o:Objective){return Math.floor(this.score(o));}
  areaName(id:string){return this.work()!.areas.find(a=>a.id===id)?.name;}
  async goalAction(item:Objective,action:string,comment=''){
    if(this.savingGoal)return;
    if(action==='Return'&&!comment.trim()){this.message.set(this.tr('Enter a transition reason.'));return;}
    this.savingGoal=true;
    try{
      const r=await fetch('/api/objectives',{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},
        body:JSON.stringify({item,action,comment})});
      if(!r.ok){this.message.set(r.status===409?'Work changed or was archived. Reload before editing.':'Check targets, links and reviewers.');return;}
      this.goal=null;await this.refresh();
    }catch{this.message.set('Connection interrupted. Reload to confirm changes.');}
    finally{this.savingGoal=false;}
  }
  meeting:Meeting|null=null;
  savingMeeting=false;
  get destinations(){return this.areas.filter(a=>!a.archived&&!this.areas.some(p=>p.id===a.productId&&p.archived));}
  startMeeting(m?:Meeting){
    this.meeting=m?{...m,count:1,intervalDays:7}:{name:'',teamId:this.team,areaId:this.destinations[0]?.id??'',
      notes:'',actions:'',day:this.work()!.today,revision:0,count:1,intervalDays:7};
  }
  async saveMeeting(m:Meeting){
    if(this.savingMeeting)return;
    this.savingMeeting=true;
    try{await this.post('meetings',m);}finally{this.savingMeeting=false;}
  }
  actionTasks(id?:string){
    const ids=new Set(this.work()!.actionLinks.filter(l=>l.sourceId===id&&l.teamId===this.team).map(l=>l.ticketId));
    return this.work()!.tickets.filter(t=>ids.has(t.id!));
  }
  milestoneTeam='';
  milestoneName='';
  milestoneTarget='';
  async createRoadmapMilestone(){
    const teamId=this.milestoneTeam||this.managedTeams[0]?.id;
    if(!teamId||!this.milestoneName.trim()||!this.milestoneTarget||this.busy())return;
    this.busy.set(true);
    try{
      await this.post('plans',{teamId,kind:'Milestone',name:this.milestoneName.trim(),start:this.milestoneTarget,end:this.milestoneTarget});
      if(!this.message()){this.milestoneName=this.milestoneTarget='';this.roadmapArea='';}
    }finally{this.busy.set(false);}
  }
  get milestoneSchedule(){
    const w=this.work()!,index=new Map(w.tickets.map(t=>[t.id,t]));
    const areas=new Set(w.areas.filter(a=>a.id===this.roadmapArea||a.productId===this.roadmapArea).map(a=>a.id));
    return w.plans.filter(p=>p.kind==='Milestone').map(p=>{
      const tasks=this.milestoneWork(p).filter(t=>!this.roadmapArea||areas.has(t.areaId));
      const open=tasks.filter(t=>t.status!=='Done');
      const queue=[...open],seen=new Set<string>();
      let latest='',missing=0;
      while(queue.length){
        const task=queue.pop()!;
        if(!task.id||seen.has(task.id)||task.status==='Done')continue;
        seen.add(task.id);
        if(!task.due)missing++;
        else if(task.due>latest)latest=task.due;
        for(const id of task.requires??[]){
          const prior=index.get(id);
          if(prior)queue.push(prior);
          else missing++;
        }
      }
      const finish=missing||!latest?'':latest<w.today?w.today:latest;
      return {p,tasks,done:tasks.length-open.length,missing,finish,variance:finish?this.dayDelta(finish,p.end):null,
        blocked:open.filter(t=>this.waiting(t)||t.blocker).length};
    }).filter(r=>!this.roadmapArea||r.tasks.length).sort((a,b)=>a.p.end.localeCompare(b.p.end));
  }
  jumpToSchedule(t:Ticket){
    if(!t.due){this.edit(t);return;}
    this.clearSearch();this.byTeam=t.teamId;this.month=t.due.slice(0,7);this.navigate('Gantt');
    setTimeout(()=>document.getElementById('schedule-'+t.id)?.focus(),0);
  }
  roadmapArea='';
  dayDelta(date:string,base:string){return Math.round((Date.parse(date)-Date.parse(base))/86400000);}
  roadmapMode='All';
  get visibleTimeline(){
    const today=this.work()!.today;
    return this.timeline.filter(i=>this.roadmapMode==='All'||
      (this.roadmapMode==='Releases'?i.kind==='Release':
        !!i.date&&i.state!=='Done'&&i.state!=='Released'&&
        (this.roadmapMode==='Overdue'?i.date<today:i.date>=today&&i.date<=this.shift(today,29))));
  }
  get todayOffset(){
    const days=this.days,index=days.indexOf(this.work()!.today);
    return index<0?-1:100*(index+0.5)/days.length;
  }
  get timeline(){
    const w=this.work()!;
    const areas=w.areas.filter(a=>!this.roadmapArea||a.id===this.roadmapArea||a.productId===this.roadmapArea);
    const names=new Map(areas.map(a=>[a.id,a.name]));
    return [...w.deliveries.filter(r=>r.kind==='Release'&&names.has(r.areaId)).map(r=>({
      name:r.name,state:r.state,date:r.target,area:names.get(r.areaId),kind:r.kind,task:null as Ticket|null,
      linked:w.tickets.filter(t=>t.releaseId===r.id).length})),
      ...w.tickets.filter(t=>t.due&&names.has(t.areaId)).map(t=>({
      name:t.title,state:t.status,date:t.due,area:names.get(t.areaId),kind:t.kind,task:t,linked:0}))]
      .sort((a,b)=>(a.date||'9999-12-31').localeCompare(b.date||'9999-12-31'));
  }
  get weeks(){
    const w=this.work()!, monday=this.monday(w.utcToday);
    return [4,3,2,1].map(i=>{
      const day=this.shift(monday,-7*i);
      return {day,total:w.throughput.filter(x=>x.monday===day&&(!this.portfolioTeam||x.teamId===this.portfolioTeam))
        .reduce((sum,x)=>sum+x.total,0)};
    });
  }
  executiveHealth='';
  get executive(){
    const w=this.work()!;
    const projects=this.portfolio.filter(p=>p.a.kind==='Project'&&!p.a.archived&&
      !w.areas.some(a=>a.id===p.a.productId&&a.archived)).map(p=>{
      const missed=!!p.a.targetDate&&p.a.targetDate<w.today&&(!p.total||p.done<p.total||p.releases>0);
      const status=missed?'At risk':this.health(p);
      const reasons=[missed?this.tr('Past target'):'',...new Set(p.alerts.map(d=>this.tr(this.escalationReason(d,w.today)))),
        ...[['Overdue',p.late],['Blocked',p.blocked],['Open risks',p.risks],['Open issues',p.issues]]
          .filter(([,count])=>count).map(([key,count])=>this.tr(String(key))+' '+count)].filter(Boolean).join(' · ');
      return {...p,status,reasons,owner:this.deliveryOwner(p.a.leadId??null)};
    });
    const states=['At risk','Watch','On track','No activity'];
    projects.sort((a,b)=>states.indexOf(a.status)-states.indexOf(b.status));
    const resources=w.teams.filter(t=>!this.portfolioTeam||this.portfolioTeam===t.id).map(t=>{
      const members=this.capacityFor(t.id),measured=members.filter(c=>c.limit!=null&&c.limit>0);
      const limit=measured.reduce((n,c)=>n+c.limit!,0);
      const logged=measured.reduce((n,c)=>n+c.logged,0);
      return {t,limit,logged,missing:members.length-measured.length,percent:limit?Math.round(100*logged/limit)+'%':'—'};
    });
    const done=projects.reduce((n,p)=>n+p.done,0),total=projects.reduce((n,p)=>n+p.total,0);
    return {done,total,resources,counts:states.map(state=>({state,count:projects.filter(p=>p.status===state).length})),
      rows:projects.filter(p=>!this.executiveHealth||p.status===this.executiveHealth)};
  }
  async exportExecutive(){
    if(this.busy())return;
    this.busy.set(true);
    try{
      await this.refresh();
      if(!this.work()||this.view!=='Executive')return;
      const report=this.executive;
      const heading=[this.teamNameFor(this.portfolioTeam)||this.tr('All teams'),this.tr(this.executiveHealth||'All projects'),this.work()!.today].join(' · ');
      const {download}=await import('./export');
      await download('Excel',heading,[['Project','Project lead','Health','Target date','Done','Tasks','Open risks','Risk indicators'].map(k=>this.tr(k)),
        ...report.rows.map(p=>[p.a.name,p.owner,this.tr(p.status),p.a.targetDate||'—',String(p.done),String(p.total),String(p.risks),p.reasons])],
        'Executive-'+this.work()!.today,[['Team','Week','Logged hours','Capacity','Utilization','Without positive capacity'].map(k=>this.tr(k)),
        ...report.resources.map(r=>[r.t.name,this.week,String(this.hours(r.logged)),String(this.hours(r.limit)),r.percent,String(r.missing)])]);
    }catch{this.message.set('Could not export the report. Refresh and try again.');}
    finally{this.busy.set(false);}
  }
  healthFilter='All areas';
  comparisonIds:string[]=[];
  compareArea(id:string,checked:boolean){
    this.comparisonIds=checked?[...new Set([...this.comparisonIds,id])]:this.comparisonIds.filter(x=>x!==id);
  }
  get comparisons(){return this.visibleAreas.filter(p=>this.comparisonIds.includes(p.a.id));}
  printComparison(){window.print();}
  escalationReason(d:Delivery,today:string){
    if(d.state==='Released'||d.state==='Resolved')return '';
    if(d.kind!=='Release'&&d.severity==='Critical')return 'Critical';
    if(d.target&&d.target<today)return d.kind==='Release'?'Overdue release':'Overdue response';
    return '';
  }
  get escalations(){
    const w=this.work()!, managed=new Set(this.managedTeams.map(t=>t.id));
    const active=new Set(w.areas.filter(a=>!a.archived&&
      !w.areas.some(b=>b.id===a.productId&&b.archived)).map(a=>a.id));
    return w.deliveries.filter(d=>managed.has(d.teamId)&&active.has(d.areaId)&&this.escalationReason(d,w.today))
      .sort((a,b)=>Number(b.severity==='Critical')-Number(a.severity==='Critical')||
        (a.target||'9999').localeCompare(b.target||'9999'));
  }
  reviewEscalation(d:Delivery){
    this.navigate('Delivery');
    this.team=d.teamId;this.area=d.areaId;this.sprint='';this.entry=null;
  }
  deliveryOwner(id:string|null){
    return this.work()?.members.find(m=>m.id===id)?.name??this.tr('Unassigned');
  }
  health(p:{alerts:Delivery[];late:number;blocked:number;risks:number;issues:number;total:number;releases:number}){
    return p.alerts.length||p.late||p.blocked?'At risk':p.risks||p.issues?'Watch':p.total||p.releases?'On track':'No activity';
  }
  get visibleAreas(){
    return this.portfolio.filter(p=>this.healthFilter==='All areas'||this.health(p)===this.healthFilter);
  }
  get deliveryChange(){
    const weeks=this.weeks;
    return weeks[3].total+weeks[2].total-weeks[1].total-weeks[0].total;
  }
  get sprintSnapshot(){
    const points=this.series;
    if(!points.length)return null;
    const last=points[points.length-1];
    return {scope:last.scope,change:last.scope-points[0].scope,done:last.scope-last.remaining};
  }
  get averageVelocity(){
    const closed=this.finishedSprints;
    return closed.length?(closed.reduce((sum,p)=>sum+p.completed,0)/closed.length).toFixed(1):'—';
  }
  get maxWeek(){return Math.max(1,...this.weeks.map(x=>x.total));}
  get overview(){
    const rows=this.portfolio;
    const total=rows.reduce((n,p)=>n+p.total,0);
    const done=rows.reduce((n,p)=>n+p.done,0);
    return {total,done,percent:total?Math.round(done*100/total):0,
      late:rows.reduce((n,p)=>n+p.late,0),blocked:rows.reduce((n,p)=>n+p.blocked,0),
      risks:rows.reduce((n,p)=>n+p.risks,0),issues:rows.reduce((n,p)=>n+p.issues,0)};
  }
  get portfolio(){
    const w=this.work()!;
    return w.areas.filter(a=>!this.portfolioTeam||a.teams.includes(this.portfolioTeam)).map(a=>{
      const items=w.tickets.filter(t=>t.areaId===a.id&&(!this.portfolioTeam||t.teamId===this.portfolioTeam));
      const open=items.filter(t=>t.status!=='Done');
      const records=w.deliveries.filter(d=>d.areaId===a.id&&(!this.portfolioTeam||d.teamId===this.portfolioTeam));
      const archived=a.archived||w.areas.some(b=>b.id===a.productId&&b.archived);
      const alerts=archived?[]:records.filter(d=>this.escalationReason(d,w.today));
      const next=records.filter(d=>d.kind==='Release'&&d.state!=='Released'&&d.target)
        .sort((x,y)=>x.target!.localeCompare(y.target!))[0];
      return {a,alerts,next,total:items.length,done:items.length-open.length,blocked:open.filter(t=>t.blocker||this.waiting(t)).length,
        late:open.filter(t=>t.due&&t.due<w.today).length,risks:records.filter(d=>d.kind==='Risk'&&d.state!=='Resolved').length,
        issues:records.filter(d=>d.kind==='Issue'&&d.state!=='Resolved').length,
        releases:records.filter(d=>d.kind==='Release'&&d.state!=='Released').length};
    }).sort((a,b)=>b.alerts.length-a.alerts.length||b.late-a.late||b.blocked-a.blocked);
  }
  openDelivery(a:Area){
    this.team=this.portfolioTeam||a.teams[0];this.area=a.id;this.entry=null;this.sprint='';this.view='Delivery';
  }
  get register(){return this.work()?.deliveries.filter(d=>d.teamId===this.team && d.areaId===this.area)??[];}
  get releases(){return this.register.filter(d=>d.kind==='Release');}
  releaseAnalytics(today:string){
    const releases=this.releases;
    const scope=releases.map(d=>this.releaseReadiness(d));
    const checks=releases.map(d=>this.checklistProgress(d));
    return {total:releases.length,planned:releases.filter(d=>d.state==='Planned').length,
      ready:releases.filter(d=>d.state==='Ready').length,released:releases.filter(d=>d.state==='Released').length,
      overdue:releases.filter(d=>d.state!=='Released'&&d.target&&d.target<today).length,
      scopeTotal:scope.reduce((n,x)=>n+x.total,0),scopeDone:scope.reduce((n,x)=>n+x.done,0),
      blocked:scope.reduce((n,x)=>n+x.blocked.length,0),waiting:scope.reduce((n,x)=>n+x.waiting.length,0),
      required:checks.reduce((n,x)=>n+x.total,0),checked:checks.reduce((n,x)=>n+x.done,0)};
  }

  milestoneWork(p:Plan){
    return this.work()!.tickets.filter(t=>t.teamId===p.teamId&&t.milestoneId===p.id);
  }
  approvalBlocked(e:Delivery){
    if(e.state!=='Released'||!(this.rules?.releaseApproval||e.reviewRequired))return false;
    const saved=this.register.find(r=>r.id===e.id);
    return !this.lead||!saved?.readyBy||saved.readyBy===this.me?.id||saved.state!=='Ready'||
      saved.name!==e.name.trim()||saved.target!==e.target||saved.owner!==e.owner||saved.notes!==e.notes||saved.readinessChecklist!==e.readinessChecklist;
  }
  linkedWork(id?:string){return this.tickets.filter(t=>t.releaseId===id);}
  releaseReadiness(d:Delivery){
    const tasks=d.id?(this.work()?.tickets??[]).filter(t=>t.releaseId===d.id&&t.teamId===d.teamId&&t.areaId===d.areaId):[];
    const done=this.completed(tasks);
    const unfinished=tasks.filter(t=>t.status!=='Done');
    const blocked=unfinished.filter(t=>!!t.blocker?.trim()||t.status==='Blocked');
    const waiting=unfinished.filter(t=>this.waiting(t)>0);
    return {total:tasks.length,done,remaining:unfinished.length,blocked,waiting,
      percent:tasks.length?Math.round(100*done/tasks.length):null};
  }
  newDelivery(kind:string){
    this.entry={teamId:this.team,areaId:this.area,name:'',kind,state:kind==='Release'?'Planned':'Open',
      owner:null,target:null,severity:'Medium',notes:'',revision:0};
  }
  editDelivery(d:Delivery){this.entry={...d};}
  releaseChecks(d:Delivery):ReleaseCheck[]{
    try {const items=JSON.parse(d.readinessChecklist||'[]');return Array.isArray(items)?items:[];}catch{return [];}
  }
  setReleaseChecks(d:Delivery,items:ReleaseCheck[]){d.readinessChecklist=JSON.stringify(items);}
  addReleaseCheck(d:Delivery){
    const items=this.releaseChecks(d);if(items.length>=40)return;
    this.setReleaseChecks(d,[...items,{label:'',required:true,complete:false,evidence:null}]);
  }
  changeReleaseCheck(d:Delivery,index:number,patch:Partial<ReleaseCheck>){
    const items=this.releaseChecks(d);if(!items[index])return;
    items[index]={...items[index],...patch};this.setReleaseChecks(d,items);
  }
  removeReleaseCheck(d:Delivery,index:number){this.setReleaseChecks(d,this.releaseChecks(d).filter((_,i)=>i!==index));}
  generateReleaseNotes(d:Delivery){
    if(!d.id||d.state==='Released')return;
    const tasks=(this.work()?.tickets??[]).filter(t=>t.releaseId===d.id&&t.teamId===d.teamId&&t.areaId===d.areaId&&t.status==='Done');
    const groups=new Map<string,string[]>();
    for(const t of tasks){
      const kind=t.kind==='Bug'?'Bug fixes':t.kind==='Feature'?'Features':'Other improvements';
      const lines=groups.get(kind)??[];lines.push('- '+t.title.replace(/[\r\n]+/g,' '));groups.set(kind,lines);
    }
    const notes=['Release '+d.name,...Array.from(groups,([kind,lines])=>kind+'\n'+lines.sort().join('\n'))].join('\n\n');
    if(notes.length>4000){this.message.set('Generated release notes exceed 4000 characters. Reduce the scope or write a summary.');return;}
    if(tasks.length)d.notes=notes;
  }
  checklistProgress(d:Delivery){
    const items=this.releaseChecks(d),required=items.filter(x=>x.required);
    return {items,total:required.length,done:required.filter(x=>x.complete).length};
  }
  invalidReleaseChecks(d:Delivery){
    const items=this.releaseChecks(d);
    return items.some(x=>!x.label.trim()||(d.state==='Released'&&x.required&&!x.complete));
  }
  async saveDelivery(){
    if(!this.entry || this.busy())return;
    this.busy.set(true);
    try{
      const r=await fetch('/api/delivery',{method:'POST',headers:{'Content-Type':'application/json','X-Work':'1'},body:JSON.stringify(this.entry)});
      if(!r.ok){this.message.set(r.status===409?'Check version uniqueness, readiness, unfinished work or concurrent changes.':'Check the entry and your access.');return;}
      this.entry=null;await this.refresh();
    }finally{this.busy.set(false);}
  }
  get sprintOutlook(){
    const p=this.current,w=this.work();
    if(!p||p.closed||!w)return null;
    const members=w.members.filter(m=>m.teamId===p.teamId&&m.active&&m.role!=='Viewer');
    const budgets=new Map(w.allocations.map(a=>[a.memberId+a.monday,a.minutes]));
    let capacity=0,missing=0;
    const duration=this.dayDelta(p.end,p.start)+1;
    for(let offset=0;offset<duration;){
      const date=this.shift(p.start,offset),week=this.monday(date);
      const days=Math.min(duration-offset,7-this.dayDelta(date,week));
      for(const member of members){
        const minutes=budgets.get(member.id+week);
        if(minutes==null)missing++;
        else capacity+=minutes*days/7;
      }
      offset+=days;
    }
    const items=this.backlog;
    const effort=items.reduce((sum,t)=>sum+(t.estimateMinutes||0),0);
    const unknown=items.filter(t=>!t.estimateMinutes).length;
    const history=this.trendTeam===this.team?this.finishedSprints.flatMap(s=>{
      const plan=this.plans.find(x=>x.id===s.id);
      return plan&&plan.end<p.start?[{end:plan.end,days:this.dayDelta(plan.end,plan.start)+1,count:s.completed}]:[];
    }).sort((a,b)=>b.end.localeCompare(a.end)).slice(0,3):[];
    const expected=history.length?Math.floor(duration*history.reduce((n,r)=>n+r.count,0)/history.reduce((n,r)=>n+r.days,0)):null;
    return {capacity:Math.round(capacity),missing,effort,unknown,expected,count:items.length,sample:history.length,
      complete:!!members.length&&!missing&&!unknown};
  }
  get burnGuide(){
    const plan=this.plans.find(p=>p.id===this.trendId),points=this.series;
    if(!plan||!points.length)return null;
    const length=this.dayDelta(plan.end,plan.start)+1;
    // Observations are end-of-day snapshots. The full-scope baseline is immediately
    // before the first sprint day; the final day's target is zero.
    const target=points.map(p=>points[0].scope*Math.max(0,Math.min(1,this.dayDelta(plan.end,p.day)/Math.max(1,length))));
    const line=`10,${190-180*points[0].scope/this.scale} 590,190`;
    const last=points[points.length-1];
    return {line,delta:Math.round((last.remaining-target[target.length-1])*10)/10,
      rate:last.scope?Math.round(100*(last.scope-last.remaining)/last.scope)+'%':'—'};
  }
  trendStatus=signal<'idle'|'loading'|'ready'|'error'>('idle');
  private trendRequest=0;
  async loadTrend(){
    const team=this.team,request=++this.trendRequest;
    this.trendTeam=team;this.trendId='';this.trend.set([]);
    this.trendStatus.set(team?'loading':'idle');
    if(!team)return;
    try{
      const r=await fetch('/api/teams/'+team+'/metrics');
      if(!r.ok)throw new Error('Metrics unavailable');
      const data:SprintResult[]=await r.json();
      if(this.team!==team||request!==this.trendRequest)return;
      this.trendId=data.find(s=>!s.closed)?.id??data.at(-1)?.id??'';
      this.trend.set(data);
      this.trendStatus.set('ready');
    }catch{
      if(this.team===team&&request===this.trendRequest)this.trendStatus.set('error');
    }
  }
  get finishedSprints(){return this.trend().filter(t=>t.closed);}
  get peak(){return Math.max(1,...this.finishedSprints.map(t=>t.completed));}
  get series(){return this.trend().find(t=>t.id===this.trendId)?.points??[];}
  get scale(){return Math.max(1,...this.series.map(p=>p.scope));}
  get burnPlan(){return this.plans.find(p=>p.id===this.trendId);}
  burnX(day:string){
    const plan=this.burnPlan;
    if(!plan)return 10;
    const length=Math.max(1,this.dayDelta(plan.end,plan.start)+1);
    return 10+580*Math.max(0,Math.min(1,(this.dayDelta(day,plan.start)+1)/length));
  }
  line(key:'scope'|'remaining'){
    const data=this.series, max=this.scale;
    return data.map(p=>this.burnX(p.day)+','+(190-180*p[key]/max)).join(' ');
  }
  navigate(tab:string){
    this.productIdView='';this.productSearch='';
    this.detailsId='';this.feed.set(null);this.editingProject=null;
    if(tab!=='Projects'){this.projectQuery=this.gridTeam=this.gridProduct='';this.includeArchived=false;}
    this.resetBatch();
    if(tab==='Templates'&&!this.lead&&this.managedTeams.length){
      this.team=this.managedTeams[0].id;this.sprint='';this.reset();
    }
    this.clearRevisions();this.resetThread();this.view=tab;this.noteDraft=null;this.kitDraft=null;this.launchProduct=null;this.budgetDraft=null;this.placement=null;this.goal=null;this.meeting=null;this.card=null;this.draft=null;this.entry=null;this.message.set('');
    if(tab==='Profile')this.resetAccount();
    if(tab==='Settings')this.chooseProfile(this.work()?.editable[0]??'');
    if(tab==='Workflow')this.loadFlow();
    this.audit.set([]);
    if(tab==='Sprints'||tab==='Planning')void this.loadTrend();
  }
  async loadCode(id:string){
    const r=await fetch('/api/tickets/'+id+'/code');
    if(r.ok && this.draft?.id===id)this.code.set(await r.json());
  }
  audit=signal<{id:string;actor:string;target:string;action:string;at:string;detail:string}[]>([]);
  edges:string[]=[]; reasons:string[]=[]; revision=0;
  get me(){return this.people.find(m=>this.work()?.mine.includes(m.id));}
  get deliveryAccess(){return this.lead || (this.role==='Member' && this.me?.canDelivery);}
  get flow(){return this.work()?.workflows.find(x=>x.id===this.team);}
  get pref(){return this.work()?.preferences.find(p=>p.id===this.me?.id);}
  requiresReason(from:string,to:string){
    if(this.flow)return this.flow.reasons.includes(from+'>'+to);
    return to==='In Progress' && ['In Review','Testing','Done'].includes(from);
  }
  loadFlow(){
    this.revision=this.flow?.revision??0;
    this.edges=this.flow?[...this.flow.edges]:this.stages.flatMap(s=>this.defaults(s).filter(t=>t!==s).map(t=>s+'>'+t));
    this.reasons=this.flow?[...this.flow.reasons]:this.edges.filter(e=>e.endsWith('>In Progress')&&!e.startsWith('To Do>'));
  }
  choose(key:string,mode:string){
    this.edges=this.edges.filter(x=>x!==key);this.reasons=this.reasons.filter(x=>x!==key);
    if(mode!=='Off')this.edges.push(key);
    if(mode==='Reason')this.reasons.push(key);
  }
  async publish(){
    const id=this.team;
    await this.post('workflow',{id,edges:this.edges,reasons:this.reasons,revision:this.revision});
    if(id===this.team&&!this.message()){this.loadFlow();this.message.set('Workflow published.');}
  }
  auditQuery='';
  activityQuery='';
  get filteredAudit(){
    const q=this.auditQuery.trim().toLowerCase();
    return this.audit().filter(e=>[e.action,e.at,e.detail,this.adminLabel(e.actor),this.adminLabel(e.target)]
      .join(' ').toLowerCase().includes(q));
  }
  get filteredHistory(){
    const q=this.activityQuery.trim().toLowerCase();
    return this.history().filter(line=>line.toLowerCase().includes(q));
  }
  async readAudit(){
    this.auditQuery='';
    const id=this.managed?.id;
    this.audit.set([]);
    if(!id)return;
    const r=await fetch('/api/audit/'+id);
    if(r.ok && this.managed?.id===id)this.audit.set(await r.json());
  }
  adminLabel(id:string){return this.work()?.members.find(m=>m.id===id)?.name??id;}
  account=signal<AccountProfile|null>(null);
  systemDark=signal(matchMedia('(prefers-color-scheme: dark)').matches);
  savingTask=signal(false);
  private original='';
  get dark(){
    const theme=this.work()?.personal?.theme??'Light';
    return theme==='Dark'||(theme==='System'&&this.systemDark());
  }
  tr(text:string){return this.work()?.personal?.language==='am'?(am[text]??text):text;}
  resetAccount(){
    this.account.set({...this.work()?.personal??{name:this.displayName,jobTitle:'',theme:'Light',language:'en',
      landing:'Workspace',compact:false,revision:0}});
  }
  async saveAccount(p:AccountProfile){
    if(this.busy())return;
    this.busy.set(true);
    try{
      const r=await fetch('/api/profile',{method:'POST',headers:{'X-Work':'1','Content-Type':'application/json'},body:JSON.stringify(p)});
      if(!r.ok){this.message.set(r.status===409?'Profile changed. Refresh and reload your profile.':'Check your profile fields.');return;}
      await this.refresh();
      this.resetAccount();this.message.set('Profile saved.');
    }catch{this.message.set('Unable to confirm changes. Refresh before retrying.');}
    finally{this.busy.set(false);}
  }
  get dirty(){return !!this.draft && (JSON.stringify(this.draft)!==this.original || !!this.comment.trim() || !!this.file);}
  closeTask(event?:Event){
    event?.preventDefault();
    if(this.savingTask()||this.sending())return;
    if(!this.dirty||confirm(this.tr('Discard unsaved changes?'))){this.draft=null;this.message.set('');}
  }
  errorFor(d:Ticket){
    if(d.status==='Done'&&(!d.id||this.ticket(d.id)?.status!=='Done')&&this.rules?.requireChecklist&&
      this.checklist(d.description).some(item=>!item.done))return 'Complete the checklist before closing this task.';
    if(!d.title.trim())return 'Enter a title.';
    if(d.id&&this.ticket(d.id)?.revision!==d.revision)return 'This task changed. Close and reopen it before saving.';
    if(!d.assignee&&d.status!=='Backlog')return 'Choose an owner before leaving the backlog.';
    if(d.startDate&&d.due&&d.startDate>d.due)return 'Due date must be on or after the start date.';
    if(d.estimateMinutes!=null&&(!Number.isInteger(d.estimateMinutes)||d.estimateMinutes<1||d.estimateMinutes>1000000))return 'Enter a positive estimate in whole minutes.';
    if(d.repeatDays!=null&&(!d.due||!Number.isInteger(d.repeatDays)||d.repeatDays<1||d.repeatDays>365))return 'Repeating tasks need a deadline and an interval of 1–365 days.';
    if(d.status==='Done'&&d.blocker?.trim())return 'Clear the blocker before completing this task.';
    if(this.needsReason&&!d.reason?.trim())return 'Enter a transition reason.';
    return '';
  }
  async saveTask(event?:Event){
    event?.preventDefault();
    const d=this.draft;
    if(!d||this.archived||this.savingTask()||this.sending()||(!this.lead&&!this.canMove(d))||this.errorFor(d))return;
    if((this.comment.trim()||this.file)&&!confirm(this.tr('Discard the unposted comment and save?')))return;
    this.savingTask.set(true);
    try{await this.post('tickets',{...d,title:d.title.trim()});}
    finally{this.savingTask.set(false);}
  }
  constructor() {
    matchMedia('(prefers-color-scheme: dark)').addEventListener('change',e=>this.systemDark.set(e.matches));
    window.addEventListener('beforeunload',e=>{if(this.dirty){e.preventDefault();e.returnValue=true;}});
    void this.demoOptions();
    this.hub.on('InboxChanged',()=>void this.refresh(true));
    this.hub.onreconnecting(()=>this.live.set(false));
    this.hub.onclose(()=>this.live.set(false));
    this.hub.onreconnected(()=>{this.live.set(true);void this.refresh(true);});
    void this.refresh().then(()=>this.connect());
    setInterval(()=>{if(!document.hidden)void this.refresh(true).then(()=>this.connect());},30000);
  }
  get people() { return this.work()?.members.filter(m => m.teamId === this.team) ?? []; }
  get role() { return this.people.find(m => this.work()?.mine.includes(m.id))?.role; }
  get lead() { return this.role === 'Admin' || this.role === 'Lead'; }
  get areas() { return this.work()?.areas.filter(a => a.teams.includes(this.team)) ?? []; }
  get selected() { return this.areas.find(a => a.id === this.area); }
  get archived() { return this.selected?.archived || this.areas.some(a => a.id === this.selected?.productId && a.archived); }
  get tickets() { return this.work()?.tickets.filter(t => t.teamId === this.team && t.areaId === this.area) ?? []; }
  person(id:string|null) { return this.people.find(m => m.id === id)?.name ?? 'Unassigned'; }
  reset() { this.area = this.areas[0]?.id ?? ''; this.parent = null; this.draft = null; }
  async refresh(background=false) {
    const seq=++this.sequence;
    try {
      const r = await fetch('/api/work');
      if(seq!==this.sequence)return;
      if (!r.ok) { this.clearRevisions();this.navigate('My Tasks');this.work.set(null); this.message.set(r.status === 403 ? 'Ask your administrator for team access.' : 'Sign in to view your teams.'); return; }
      const updated:Work=await r.json();
      if(seq!==this.sequence)return;
      const prior=this.work();
      if(prior){
        const permissions=(w:Work)=>w.members.filter(m=>w.mine.includes(m.id))
          .map(m=>[m.id,m.role,m.canComment,m.canLog,m.canComplete,m.canDelivery].join(':'));
        const currentPermissions=new Set(permissions(updated));
        if(permissions(prior).some(key=>!currentPermissions.has(key))){
          this.navigate('My Tasks');
          this.audit.set([]);this.history.set([]);this.notes.set([]);this.code.set([]);this.trend.set([]);
          this.clearSearch();
        }else if(Object.keys(this.revisions()).length){
          const old=new Map(prior.pages.map(p=>[p.pageId,p.revision]));
          if(old.size!==updated.pages.length||updated.pages.some(p=>old.get(p.pageId)!==p.revision))this.clearRevisions();
        }
      }
      if(!this.month)this.month=updated.today.slice(0,7);
      if(!this.week)this.week=this.monday(updated.today);
      const initial=!this.work();
      this.loadPanels(updated);
      this.work.set(updated);
      if(this.view==='Projects'&&this.detailProject)void this.loadProjectFeed();
      if(this.view==='Settings'&&!updated.editable.includes(this.settings()?.id??''))this.navigate('My Tasks');
      if(this.view==='Administration'&&!this.adminTeams.length)this.view='My Tasks';
      if (!this.work()?.teams.some(t=>t.id===this.team)) { this.team = this.work()?.teams[0]?.id ?? ''; this.reset(); }
      const pref=updated.personal;
      document.documentElement.lang=pref?.language||'en';
      if(initial)this.view=pref && pref.landing!=='Workspace'?pref.landing:this.profile?.landing??'My Tasks';
      if(this.view==='Sprints' && (this.trendTeam!==this.team || !background))void this.loadTrend();
      if(!background)this.message.set('');
    } catch { this.message.set('Unable to connect.'); }
  }
  async post(path:string, body:unknown) {
    try {
      const r = await fetch('/api/'+path, {method:'POST', headers:{'X-Work':'1','Content-Type':'application/json'},body:JSON.stringify(body)});
      if (!r.ok && r.status===400 && (path==='tickets'||path==='workflow'||path==='sheets')){
        this.message.set((await r.json().catch(()=>null))?.toString() || 'Check required fields and workflow rules.');return;
      }
      if (!r.ok) { this.message.set(r.status === 409 ? 'Work changed or was archived. Reload before editing.' : 'Unable to save. Check access and required fields.'); return; }
      if(path==='planning/cards')this.card=null;
      if(path==='budgets')this.budgetDraft=null;
      if(path==='knowledge'){this.noteDraft=null;this.pageFile=null;}
      if(path==='discussions'){
        const p:Discussion=await r.json();
        if(p.parentId)this.replying=this.replyText='';
        else {this.bodyText='';this.focusThread='';this.channel=p.channel;}
      }
      if(path==='kits')this.kitDraft=null;
      if(path==='kits/create'){this.area=(await r.json()).id;this.view='List';this.sprint='';}
      if(path==='structure'){this.departmentName='';this.placement=null;}
      if(path==='meetings')this.meeting=null;
      if(path==='preferences'){await this.refresh();this.message.set('Email preferences saved.');return;}
      if (path === 'logout') { location.reload(); return; }
      if (path==='plans') {const p:Plan=await r.json();this.planName='';if(p.kind==='Sprint')this.sprint=p.id;}
      if (path === 'areas') { this.area = (await r.json()).id; this.name = ''; }
      this.draft = null;
      await this.refresh();
    } catch { this.message.set('Connection interrupted. Reload to confirm changes.'); }
  }
  productSearch='';
  productTeam='';
  productHistory=false;
  productIdView='';
  productSaving=signal(false);
  productError=signal('');
  productDraft={id:'',name:'',description:'',leadId:'',teams:[] as string[],projectRevision:0};
  get productOwners(){
    return this.work()!.members.filter(m=>this.productDraft.teams.includes(m.teamId)&&m.active&&m.role!=='Viewer');
  }
  startProduct(dialog:HTMLDialogElement,a?:Area){
    const team=this.managedTeams.find(t=>t.id===this.productTeam)??this.managedTeams[0];
    this.productDraft={id:a?.id??'',name:a?.name??'',description:a?.description??'',leadId:a?.leadId??'',
      teams:a?[...a.teams]:[team.id],projectRevision:a?.projectRevision??0};
    this.productError.set('');this.changes.detectChanges();
    queueMicrotask(()=>{if(dialog.isConnected&&!dialog.open)dialog.showModal();});
  }
  async saveProduct(dialog:HTMLDialogElement){
    const p=this.productDraft;
    if(!p.name.trim()||this.productSaving())return;
    this.productSaving.set(true);this.productError.set('');
    try{
      const r=await fetch(p.id?'/api/products/'+p.id:'/api/areas',{method:'POST',
        headers:{'X-Work':'1','Content-Type':'application/json'},
        body:JSON.stringify({...p,id:p.id||undefined,kind:'Product',name:p.name.trim(),leadId:p.leadId||null})});
      if(!r.ok){this.productError.set(r.status===409?'Work changed or was archived. Reload before editing.':'Check product details and permissions.');return;}
      const saved:Area=await r.json();
      dialog.close();this.productSearch='';
      if(!p.id)this.productTeam=p.teams[0];
      await this.refresh();
      this.productIdView=saved.id;
      this.changes.markForCheck();
    }catch{this.productError.set('Refresh Products to verify the change.');}
    finally{this.productSaving.set(false);}
  }
  get productSummaries(){
    const w=this.work()!,team=this.productTeam,query=this.productSearch.trim().toLowerCase();
    const scope=w.areas.filter(a=>(!team||a.teams.includes(team))&&(this.productHistory||!a.archived));
    const groups=new Map<string,Ticket[]>();
    for(const t of w.tickets){
      if(team&&team!==t.teamId)continue;
      const rows=groups.get(t.areaId)??[];rows.push(t);groups.set(t.areaId,rows);
    }
    const summary=(area:Area,tasks:Ticket[])=>{
      const open=tasks.filter(t=>t.status!=='Done');
      return {area,total:tasks.length,done:tasks.length-open.length,percent:this.completionPercent(tasks),
        overdue:open.filter(t=>t.due&&t.due<w.today).length,blocked:open.filter(t=>t.blocker||this.waiting(t)).length,
        unassigned:open.filter(t=>!t.assignee).length};
    };
    return scope.filter(a=>a.kind==='Product'&&(!this.productIdView||this.productIdView===a.id))
      .map(a=>{
        const projects=scope.filter(p=>p.kind==='Project'&&p.productId===a.id).sort((x,y)=>x.name.localeCompare(y.name));
        const areas=[a,...projects];
        const rows=areas.map(x=>summary(x,groups.get(x.id)??[]));
        return {...summary(a,areas.flatMap(x=>groups.get(x.id)??[])),rows,projects,owner:this.deliveryOwner(a.leadId||null)};
      }).filter(p=>this.productIdView||[p.area.name,p.owner,...p.projects.map(a=>a.name)].join(' ').toLowerCase().includes(query))
      .sort((x,y)=>x.area.name.localeCompare(y.area.name));
  }
  showLinkedProject(a:Area){
    const team=this.productTeam||a.teams[0];
    this.navigate('Projects');this.showProject(a,team);
  }
  browseLinked(a:Area){
    this.navigate('Projects');this.gridProduct=a.id;this.gridTeam=this.productTeam;
    this.projectQuery='';this.includeArchived=this.productHistory;
  }
  async exportProduct(id:string){
    if(this.busy())return;
    this.busy.set(true);
    try{
      await this.refresh();
      const p=this.productSummaries.find(x=>x.area.id===id);
      if(!p||this.view!=='Products')return;
      const {download}=await import('./export');
      const rows=[...p.rows,p].map((x,i)=>[i===p.rows.length?this.tr('Total'):i===0?this.tr('Direct tasks'):x.area.name,
        String(x.total),String(x.done),String(x.total-x.done),String(x.overdue),String(x.blocked),String(x.unassigned),x.percent+'%']);
      await download('Excel',[p.area.name,p.owner,this.teamNameFor(this.productTeam)||this.tr('All teams'),this.work()!.today].join(' · '),
        [['Scope','Tasks','Done','Open','Overdue','Blocked','Unassigned','Completed'].map(k=>this.tr(k)),...rows],'Product-'+this.work()!.today);
    }catch{this.message.set('Could not export the report. Refresh and try again.');}
    finally{this.busy.set(false);}
  }
  detailsId='';
  projectTab='Overview';
  editingProject:Area|null=null;
  roster:string[]=[];
  feed=signal<{activity:{id:string;actor:string;at:string;ticketId:string;revision:number;title:string}[];
    files:{id:string;filename:string;at:string;title:string}[]}|null>(null);
  feedFailed=signal(false);
  private feedRequest=0;
  get detailProject(){
    return this.detailsId&&this.selected?.id===this.detailsId?this.selected:null;
  }
  showProject(a:Area,team:string){
    this.team=team;this.area=this.detailsId=a.id;this.sprint='';this.projectTab='Overview';
    this.boardQuery='';this.boardFilter='All cards';
    this.feed.set(null);void this.loadProjectFeed();
  }
  async loadProjectFeed(){
    const seq=++this.feedRequest,id=this.detailsId,team=this.team;
    this.feedFailed.set(false);
    try{
      const res=await fetch('/api/projects/'+id+'/'+team);
      if(!res.ok)throw new Error();
      const data=await res.json();
      if(seq===this.feedRequest&&this.detailsId===id&&this.team===team)this.feed.set(data);
    }catch{if(seq===this.feedRequest){this.feed.set(null);this.feedFailed.set(true);}}
  }
  get projectPages(){return this.work()!.pages.filter(p=>p.areaId===this.area&&p.teamId===this.team&&p.assetId);}
  get scheduleRows(){
    const items=this.tickets.filter(t=>t.due).sort((a,b)=>a.due!.localeCompare(b.due!));
    if(!items.length)return [];
    const first=Math.min(...items.map(t=>Date.parse(t.startDate||t.due!)));
    const range=Date.parse(items[items.length-1].due!)-first+86400000;
    return items.map(t=>{
      const start=Date.parse(t.startDate||t.due!);
      return {t,left:(start-first)*100/range,width:(Date.parse(t.due!)-start+86400000)*100/range};
    });
  }
  get projectMilestones(){
    return this.plans.filter(p=>p.kind==='Milestone').map(p=>({p,items:this.tickets.filter(t=>t.milestoneId===p.id)}))
      .filter(x=>x.items.length);
  }
  projectStage(stage:string){return this.tickets.filter(t=>t.status===stage).length;}
  get projectPeople(){
    const a=this.detailProject;
    return this.people.filter(m=>m.id===a?.leadId||a?.contributors?.includes(m.id)||this.tickets.some(t=>t.assignee===m.id))
      .map(m=>({m,open:this.tickets.filter(t=>t.assignee===m.id&&t.status!=='Done').length}));
  }
  editProjectInfo(a:Area,dialog:HTMLDialogElement){
    this.editingProject=a;
    this.roster=(a.contributors??[]).filter(id=>this.people.some(m=>m.id===id&&m.active));
    this.projectForm={name:a.name,teamId:this.team,productId:a.productId??'',description:a.description??'',
      startDate:a.startDate??'',targetDate:a.targetDate??'',leadId:a.leadId??'',kitId:'',template:false};
    this.projectError.set('');this.changes.detectChanges();
    queueMicrotask(()=>{if(dialog.isConnected&&!dialog.open)dialog.showModal();});
  }
  toggleContributor(id:string,checked:boolean){
    this.roster=checked?[...this.roster,id]:this.roster.filter(x=>x!==id);
  }
  async archiveProject(a:Area){
    if(!this.lead||this.archived||!confirm(this.tr('Archive this project and make its tasks read-only?')))return;
    await this.post('areas/'+a.id+'/archive',{});
    if(this.selected?.archived)this.detailsId='';
  }
  projectQuery='';
  gridTeam='';
  gridProduct='';
  projectList=false;
  includeArchived=false;
  projectForm={name:'',teamId:'',productId:'',description:'',startDate:'',targetDate:'',leadId:'',kitId:'',template:false};
  projectSaving=signal(false);
  projectError=signal('');
  get projectRows(){
    const w=this.work()!, q=this.projectQuery.trim().toLowerCase();
    const products=new Map(w.areas.filter(a=>a.kind==='Product').map(a=>[a.id,a]));
    const members=new Map(w.members.map(m=>[m.id,m]));
    const rows=w.areas.filter(a=>a.kind==='Project'&&(!this.gridTeam||a.teams.includes(this.gridTeam))
      &&(!this.gridProduct||this.gridProduct===(a.productId||'standalone')));
    return rows.map(a=>{
      const parent=a.productId?products.get(a.productId):null;
      const archived=!!(a.archived||parent?.archived);
      const tasks=w.tickets.filter(t=>t.areaId===a.id&&(!this.gridTeam||t.teamId===this.gridTeam));
      const open=tasks.filter(t=>t.status!=='Done');
      const attention=open.some(t=>t.blocker||this.waiting(t)||(t.due&&t.due<w.today))||
        ((!!open.length||!tasks.length)&&!!a.targetDate&&a.targetDate<w.today)||
        w.deliveries.some(d=>d.areaId===a.id&&(!this.gridTeam||d.teamId===this.gridTeam)&&this.escalationReason(d,w.today));
      const status=archived?'Archived':attention?'At risk':!tasks.length?'Planning':!open.length?'Completed':'On track';
      const people=[...new Set([a.leadId,...tasks.map(t=>t.assignee)])].flatMap(id=>{
        const member=id&&members.get(id);
        return member?[{name:member.name,initials:member.name.trim().split(/\s+/).slice(0,2).map(x=>x[0]).join('')}]:[];
      });
      const team=this.gridTeam||a.teams[0];
      return {a,team,parent:parent?.name||this.tr('Standalone'),archived,status,people,
        done:tasks.length-open.length,total:tasks.length,percent:this.completionPercent(tasks)};
    }).filter(r=>(this.includeArchived||!r.archived)&&[r.a.name,r.parent,r.a.description,...r.people.map(p=>p.name)]
      .join(' ').toLowerCase().includes(q)).sort((a,b)=>a.a.name.localeCompare(b.a.name));
  }
  openProject(a:Area,team:string,view:string){
    this.navigate(view);this.team=team;this.area=a.id;this.sprint='';this.entry=null;
  }
  startProject(dialog:HTMLDialogElement){
    this.editingProject=null;
    this.dialogKits=structuredClone(this.work()!.kits);
    const teams=this.managedTeams;
    const teamId=teams.find(t=>t.id===this.gridTeam)?.id||teams[0]?.id||'';
    this.projectForm={name:'',teamId,productId:'',description:'',startDate:'',targetDate:'',leadId:'',kitId:'',template:false};
    if(this.projectProducts.some(p=>p.id===this.gridProduct))this.projectForm.productId=this.gridProduct;
    this.projectError.set('');
    this.changes.detectChanges();
    queueMicrotask(()=>{if(dialog.isConnected&&!dialog.open)dialog.showModal();});
  }
  get projectProducts(){return this.work()!.areas.filter(a=>a.kind==='Product'&&!a.archived&&a.teams.includes(this.projectForm.teamId));}
  dialogKits:ProjectKit[]=[];
  get projectKits(){return this.dialogKits.filter(k=>k.teamId===this.projectForm.teamId);}
  get invalidProjectDates(){
    const p=this.projectForm;
    return !!(p.startDate&&p.targetDate&&p.targetDate<p.startDate);
  }
  async submitProject(dialog:HTMLDialogElement){
    const p=this.projectForm,kit=this.projectKits.find(k=>k.id===p.kitId);
    if(!p.name.trim()||!p.teamId||this.projectSaving()||this.invalidProjectDates||(p.template&&!kit))return;
    this.projectSaving.set(true);this.projectError.set('');
    try{
      const body={name:p.name.trim(),description:p.description.trim(),productId:p.productId||null,
        startDate:p.startDate||null,targetDate:p.targetDate||null,leadId:p.leadId||null,
        ...(p.template?{teamId:p.teamId,kitId:kit!.id,revision:kit!.revision}:{teams:[p.teamId],kind:'Project'})};
      const editing=this.editingProject;
      const url=editing?'/api/projects/'+editing.id:p.template?'/api/kits/create':'/api/areas';
      const r=await fetch(url,{method:'POST',
        headers:{'Content-Type':'application/json','X-Work':'1'},body:JSON.stringify(editing?{...body,teamId:p.teamId,contributors:this.roster,projectRevision:editing.projectRevision}:body)});
      if(!r.ok){this.projectError.set(r.status===409?'Work changed or was archived. Reload before editing.':'Check the project fields and your team access. Refresh if the template changed.');return;}
      const created:Area=await r.json();
      dialog.close();
      if(editing){this.editingProject=null;await this.refresh();return;}
      this.projectQuery='';this.gridTeam=p.teamId;this.gridProduct='';
      await this.refresh();
      if(this.work()?.areas.some(a=>a.id===created.id))this.openProject(created,p.teamId,'Board');
    }catch{this.projectError.set('Refresh Projects to check whether the project was created.');}
    finally{this.projectSaving.set(false);}
  }
  createArea() { void this.post('areas',{name:this.name, kind:this.kind, teams:[this.team], productId:this.kind === 'Project' ? this.parent : null}); }
  async edit(t?:Ticket) {
    this.logDay=this.work()?.today??'';this.logId=crypto.randomUUID();this.minutes=null;
    this.message.set("");
    this.activityQuery='';this.history.set([]); this.notes.set([]);
    this.comment=''; this.mention=null; this.file=null; this.noteId=crypto.randomUUID();
    if(t){if(this.team!==t.teamId){this.sprint='';this.nextId=null;}this.team=t.teamId;this.area=t.areaId;this.parent=null;}
    this.draft = t ? {...t,reason:null} : {title:'',description:'',rank:0,parentId:null,sprintId:null,milestoneId:null,teamId:this.team,areaId:this.area,kind:'Task',priority:this.profile?.priority??'Normal',status:'Backlog',assignee:null,due:null,revision:0};
    this.original=JSON.stringify(this.draft);
    if (!t?.id) return;
    this.code.set([]);void this.loadCode(t.id);
    void this.loadNotes(t.id);
    const r = await fetch('/api/tickets/'+t.id+'/history');
    if (r.ok && this.draft?.id === t.id) this.history.set((await r.json()).map((c:{snapshot:string;actor:string;at:string}) => {
      const v:Ticket = JSON.parse(c.snapshot);
      return [new Date(c.at).toLocaleString(), this.person(c.actor),v.title,v.status,this.person(v.assignee),v.priority,v.due,v.blocker,v.reason,this.plans.find(p=>p.id===v.sprintId)?.name].filter(Boolean).join(' · ');
    }));
  }
}
bootstrapApplication(WorkApp);
