import { Component, signal } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';

@Component({
  selector: 'work-root',
  template: `
    <main>
      <small>INTERNAL PILOT</small>
      <h1>Project Management</h1>
      <p role="status">{{ state() }}</p>
      <button (click)="check()">Check connection</button>
    </main>`,
  styles: `
    main { max-width: 36rem; margin: 15vh auto; padding: 2rem; font: 1rem system-ui; color: #172942 }
    small { color: #076959; letter-spacing: .14em }
    button { background: #076959; color: white; border: none; padding: .8rem 1rem; border-radius: .5rem; cursor: pointer }
  `
})
class WorkApp {
  readonly state = signal('Checking connection…');

  constructor() { void this.check(); }

  async check() {
    this.state.set('Checking connection…');
    try {
      const response = await fetch('/health/ready', { cache: 'no-store' });
      if (!response.ok || (await response.json()).status !== 'ready') throw new Error();
      this.state.set('API and database connected.');
    } catch {
      this.state.set('Connection unavailable. Try again.');
    }
  }
}

bootstrapApplication(WorkApp);
