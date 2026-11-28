import { Component } from '@angular/core';

@Component({
  selector: 'app-admin',
  standalone: true,
  template: `
    <section class="panel">
      <h2>Admin Dashboard</h2>
      <p>Protected by <code>authGuard</code> and <code>adminGuard</code>. Manage inventory SKUs, audit logs, and DLQ inspection here.</p>
    </section>
  `
})
export class AdminComponent {}
