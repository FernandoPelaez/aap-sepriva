import { TiempoReal } from '@core/services/tiempo-real';
import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Header } from '../header/header';

@Component({
  selector: 'sp-layout',
  providers: [TiempoReal],
  imports: [Header, RouterOutlet],
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss'
})
export class MainLayout { readonly canal = inject(TiempoReal); }
