import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Header } from '../header/header';
import { Sidebar } from '../sidebar/sidebar';

@Component({
  selector: 'sp-layout', imports: [Header, Sidebar, RouterOutlet],
  templateUrl: './main-layout.html', styleUrl: './main-layout.scss',
  host: { '(document:keydown.escape)': 'visible.set(false)' }
})
export class MainLayout {
  readonly visible = signal(false);
}
