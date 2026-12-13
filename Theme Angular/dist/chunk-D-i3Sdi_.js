import {_}from'./chunk-1jxuL18a.js';import {cO as di$1,a4 as W,d9 as yi$1,$ as $_,el as br,l as ar,m as lr,o as fr,p as dr,q as sr,_ as _r,r as mr,v as ur,x as gr,z as vr,B as MI,I as Ib,cS as Jn$1,aO as oe,aP as he,H as yx,y as ya$1,F as FN,n as nf,L as af,Y as Yv,N as $a$1,c as cD,s as sS,d as aD,Q as Qf,K as Kf,a8 as mD,U as UM,ab as HM,b as $M,V as ya$2,k as ka,j as Ad,cQ as KN,em as wr,bk as $t$1,O as Oa$1,aB as tr,bv as eg,a1 as Jp,en as cr,eo as pr,ep as hr,eq as yr,er as bx,bt as Kw,av as eh,es as ru,aw as Ce,et as Kc,ee as yo$1,eu as YI,ev as to$1,cP as Fi$1,ew as En$1,ex as In$1,C as S,ey as Wo$1,cZ as Qi$1,c_ as Uo$1,cg as Ex,a9 as jM,aa as BM,e as ED,g as cN,u as uN,d8 as Kt$1,a2 as Gn$1,Z as nn$1,bO as g,ez as Di$1,ac as uf,ag as SN,ah as $N,ad as VD,ae as HN,bm as QM,bn as kh,aj as rN,bo as Ph,al as sD,bY as MD,W as dN,af as sA,ai as cA,c2 as _D,dD as iD,at as Iy}from'./main-V7QBJHRX.js';import {HighlightLineNumbers as le}from'./chunk-CxEeylv5.js';var et=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="dataSource1" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            Assigned
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-sm">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.productName }}
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Budget
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.budget }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns1"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns1"></tr>
      </table>
    </div>
`,tt=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="dataSource2" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="product">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1 pl-0">
            Product
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="48" class="rounded-md" />
              <div class="ml-4">
                <h6 class="text-sm mat-subtitle-1 font-semibold">
                  {{ element.pname }}
                </h6>
                <span class="text-sm">
                  {{ element.category }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="progress">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1">
            Progress
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.progress }}%
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="status">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1">
            Status
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.status == 'low') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.status | titlecase }}
            </span>
            } @if(element.status == 'medium') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.status | titlecase }}
            </span>
            } @if(element.status == 'high') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.status | titlecase }}
            </span>
            } @if(element.status == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.status | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="sales">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1">
            Sales
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.sales }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns2"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns2"></tr>
      </table>
    </div>
`,it=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="dataSource3" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="product">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1 pl-0">
            Product
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <span class="text-{{ element.color }} bg-light-{{
                  element.color
                }} rounded-md size-10! flex items-center justify-center">
                <img [src]="element.imagePath" alt="icon" />
              </span>

              <div class="ml-4">
                <h6 class="text-sm mat-subtitle-1 font-semibold">
                  {{ element.pname }}
                </h6>
                <span class="text-sm">
                  {{ element.category }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="price">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-sm mat-subtitle-1 text-right rtl:text-left">
            Price
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm text-right rtl:text-left whitespace-nowrap">
            +{{ element.price }}
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns3"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns3"></tr>
      </table>
    </div>
`,at=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="dataSource4" class="min-w-full">
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-base mat-subtitle-1 pl-0">
            Users
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imgSrc" alt="user" width="40" class="rounded-full" />
              <div class="ml-3">
                <h5 class="mat-subtitle-1 text-sm font-semibold m-0">
                  {{ element.name }}
                </h5>
                <span class="text-xs">{{ element.post }}</span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Project Name Column -->
        <ng-container matColumnDef="pname">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-base mat-subtitle-1">
            Project Name
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.pname }}
          </td>
        </ng-container>

        <!-- Status Column -->
        <ng-container matColumnDef="status">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-base mat-subtitle-1">
            Status
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            <span class="rounded-full bg-light-{{ element.color }} text-{{
                element.color
              }} text-xs font-medium px-2 py-1">
              {{ element.status }}</span>
          </td>
        </ng-container>

        <!-- budget Column -->
        <ng-container matColumnDef="budget">
          <th mat-header-cell *matHeaderCellDef class="font-semibold text-base mat-subtitle-1 pr-0 text-right rtl:text-left">
            Budget
          </th>
          <td mat-cell *matCellDef="let element" class="font-medium text-right rtl:text-left pr-0 whitespace-nowrap">
            {{ element.budget }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns4"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns4"></tr>
      </table>
    </div>
`;var ot=`  import { Component, OnInit } from '@angular/core';
    import { MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatDividerModule } from '@angular/material/divider';

    export interface productsData {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const PRODUCT_DATA: productsData[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low'
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium'
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high'
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical'
      },
    ];

    /**
     * @title basic table */
     */
    @Component({
        selector: 'app-basic-table',
        imports: [MatTableModule, CommonModule, MatCardModule, MatDividerModule,],
        templateUrl: './basic-table.component.html'
    })
    export class AppBasicTableComponent {

      displayedColumns1: string[] = ['assigned', 'name', 'priority', 'budget'];
      dataSource1 = PRODUCT_DATA;

    }
`,nt=`  import { Component, OnInit } from '@angular/core';
    import { MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatDividerModule } from '@angular/material/divider';

    export interface performanceData {
      id: number;
      imagePath: string;
      pname: string;
      category: string;
      progress: number;
      sales: number;
      status: string;
    }

    const PROJECT_DATA: performanceData[] = [
      {
        id: 1,
        imagePath: 'assets/images/products/s6.jpg',
        pname: 'Gaming Console',
        category: 'Electronics',
        progress: 78.5,
        sales: 3.9,
        status: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/products/s9.jpg',
        pname: 'Leather Purse',
        category: 'Fashion',
        progress: 58.6,
        sales: 3.5,
        status: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/products/s7.jpg',
        pname: 'Red Velvate Dress',
        category: 'Womens Fashion',
        progress: 25,
        sales: 3.8,
        status: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/products/s4.jpg',
        pname: 'Headphone Boat',
        category: 'Electronics',
        progress: 96.3,
        sales: 3.54,
        status: 'critical',
      },
    ];

    /**
     * @title basic table */
     */
    @Component({
        selector: 'app-basic-table',
        imports: [MatTableModule, CommonModule, MatCardModule, MatDividerModule,],
        templateUrl: './basic-table.component.html'
    })
    export class AppBasicTableComponent {

      displayedColumns2: string[] = ['product', 'progress', 'status', 'sales'];
      dataSource2 = PROJECT_DATA;

    }
`,lt=`  import { Component, OnInit } from '@angular/core';
    import { MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatDividerModule } from '@angular/material/divider';

    export interface paymentData {
      id: number;
      color: string;
      imagePath: string;
      pname: string;
      category: string;
      price: number;
    }

    const PAYMENT_DATA: paymentData[] = [
      {
        id: 1,
        color: 'primary',
        imagePath: 'assets/images/svgs/icon-paypal.svg',
        pname: 'Paypal',
        category: 'Big Brands',
        price: 6235,
      },
      {
        id: 2,
        color: 'success',
        imagePath: 'assets/images/svgs/icon-office-bag.svg',
        pname: 'Wallet',
        category: 'Bill payment',
        price: 345,
      },
      {
        id: 3,
        color: 'warning',
        imagePath: 'assets/images/svgs/icon-master-card.svg',
        pname: 'Credit Card',
        category: 'Money reversed',
        price: 2235,
      },
      {
        id: 4,
        color: 'error',
        imagePath: 'assets/images/svgs/icon-pie.svg',
        pname: 'Refund',
        category: 'Bill Payment',
        price: 32,
      },
    ];

    /**
     * @title basic table */
     */
    @Component({
        selector: 'app-basic-table',
        imports: [MatTableModule, CommonModule, MatCardModule, MatDividerModule,],
        templateUrl: './basic-table.component.html'
    })
    export class AppBasicTableComponent {

      displayedColumns3: string[] = ['product', 'price'];
      dataSource3 = PAYMENT_DATA;

    }
`,rt=`  import { Component, OnInit } from '@angular/core';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { BreakpointObserver } from '@angular/cdk/layout';
    import { CommonModule } from '@angular/common';
    import { MatDividerModule } from '@angular/material/divider';

    export interface Element {
      name: string;
      post: string;
      imgSrc: string;
      pname: string;
      status: string;
      color: string;
      budget: string;
    }

    const BASIC_DATA: Element[] = [
      { 
        imgSrc: 'assets/images/profile/user-1.jpg',
        name: 'Micheal Doe',
        post: 'Web Designer',
        pname: 'Elite Admin',
        status: 'Active',
        color: 'success',
        budget: '3.9'
      },
      { 
        imgSrc: 'assets/images/profile/user-2.jpg',
        name: 'Andrew McDownland',
        post: 'Project Manager',
        pname: 'Real Homes WP Theme',
        status: 'Pending',
        color: 'warning',
        budget: '3.9'
      },
      { 
        imgSrc: 'assets/images/profile/user-3.jpg',
        name: 'Christopher Jamil',
        post: 'Frontend Engineer',
        pname: 'MedicalPro WP Theme',
        status: 'Cancel',
        color: 'error',
        budget: '3.9'
      },
      { 
        imgSrc: 'assets/images/profile/user-4.jpg',
        name: 'Mathew Anderson',
        post: 'Content Writer',
        pname: 'Hosting Press HTML',
        status: 'Completed',
        color: 'primary',
        budget: '3.9'
      },
    ];

    /**
     * @title basic table */
     */
    @Component({
        selector: 'app-basic-table',
        imports: [MatTableModule, CommonModule, MatCardModule, MatDividerModule,],
        templateUrl: './basic-table.component.html'
    })
    export class AppBasicTableComponent {

      displayedColumns4 = ['name', 'pname', 'status', 'budget'];
        dataSource4 = new MatTableDataSource<Element>(BASIC_DATA);
      
        constructor(breakpointObserver: BreakpointObserver) {
          breakpointObserver.observe(['(max-width: 600px)']).subscribe((result) => {
            this.displayedColumns4 = result.matches
              ? ['name', 'pname', 'status', 'budget']
              : ['name', 'pname', 'status', 'budget'];
          });
        }

    }
`;function Zt(e,o){e&1&&(ya$1(0,"th",38),FN(1," Assigned "),nf());}function ei(e,o){if(e&1&&(ya$1(0,"td",39)(1,"div",40),cD(2,"img",41),ya$1(3,"div",42)(4,"h6",43),FN(5),nf(),ya$1(6,"span",44),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function ti(e,o){e&1&&(ya$1(0,"th",45),FN(1," Name "),nf());}function ii(e,o){if(e&1&&(ya$1(0,"td",46),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName," ");}}function ai(e,o){e&1&&(ya$1(0,"th",45),FN(1," Priority "),nf());}function oi(e,o){if(e&1&&(ya$1(0,"span",48),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function ni(e,o){if(e&1&&(ya$1(0,"span",49),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function li(e,o){if(e&1&&(ya$1(0,"span",50),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function ri(e,o){if(e&1&&(ya$1(0,"span",51),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function mi(e,o){if(e&1&&(ya$1(0,"span",52),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function si(e,o){if(e&1&&(ya$1(0,"td",47),jM(1,oi,3,3,"span",48),jM(2,ni,3,3,"span",49),jM(3,li,3,3,"span",50),jM(4,ri,3,3,"span",51),jM(5,mi,3,3,"span",52),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function pi(e,o){e&1&&(ya$1(0,"th",45),FN(1," Budget "),nf());}function di(e,o){if(e&1&&(ya$1(0,"td",46),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function ci(e,o){e&1&&cD(0,"tr",53);}function ui(e,o){e&1&&cD(0,"tr",54);}function hi(e,o){e&1&&(ya$1(0,"th",55),FN(1," Product "),nf());}function gi(e,o){if(e&1&&(ya$1(0,"td",39)(1,"div",40),cD(2,"img",56),ya$1(3,"div",42)(4,"h6",57),FN(5),nf(),ya$1(6,"span",58),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.pname," "),sS(2),uf(" ",t.category," ");}}function fi(e,o){e&1&&(ya$1(0,"th",59),FN(1," Progress "),nf());}function bi(e,o){if(e&1&&(ya$1(0,"td",46),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.progress,"% ");}}function Ci(e,o){e&1&&(ya$1(0,"th",59),FN(1," Status "),nf());}function xi(e,o){if(e&1&&(ya$1(0,"span",52),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.status)," ");}}function _i(e,o){if(e&1&&(ya$1(0,"span",50),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.status)," ");}}function Ti(e,o){if(e&1&&(ya$1(0,"span",49),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.status)," ");}}function wi(e,o){if(e&1&&(ya$1(0,"span",51),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.status)," ");}}function yi(e,o){if(e&1&&(ya$1(0,"td",47),jM(1,xi,3,3,"span",52),jM(2,_i,3,3,"span",50),jM(3,Ti,3,3,"span",49),jM(4,wi,3,3,"span",51),nf()),e&2){let t=o.$implicit;sS(),BM(t.status=="low"?1:-1),sS(),BM(t.status=="medium"?2:-1),sS(),BM(t.status=="high"?3:-1),sS(),BM(t.status=="critical"?4:-1);}}function Mi(e,o){e&1&&(ya$1(0,"th",59),FN(1," Sales "),nf());}function Si(e,o){if(e&1&&(ya$1(0,"td",46),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.sales,"k ");}}function Di(e,o){e&1&&cD(0,"tr",53);}function vi(e,o){e&1&&cD(0,"tr",54);}function Ei(e,o){e&1&&(ya$1(0,"th",55),FN(1," Product "),nf());}function Ai(e,o){if(e&1&&(ya$1(0,"td",39)(1,"div",40)(2,"span"),cD(3,"img",60),nf(),ya$1(4,"div",42)(5,"h6",57),FN(6),nf(),ya$1(7,"span",44),FN(8),nf()()()()),e&2){let t=o.$implicit;sS(2),SN($N("text-",t.color," bg-light-",t.color," rounded-md size-10! flex items-center justify-center")),sS(),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.pname," "),sS(2),uf(" ",t.category," ");}}function Pi(e,o){e&1&&(ya$1(0,"th",61),FN(1," Price "),nf());}function Hi(e,o){if(e&1&&(ya$1(0,"td",62),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" +$",t.price," ");}}function Ri(e,o){e&1&&cD(0,"tr",53);}function Ni(e,o){e&1&&cD(0,"tr",54);}function Ii(e,o){e&1&&(ya$1(0,"th",63),FN(1," Users "),nf());}function Fi(e,o){if(e&1&&(ya$1(0,"td",39)(1,"div",40),cD(2,"img",64),ya$1(3,"div",42)(4,"h5",65),FN(5),nf(),ya$1(6,"span",44),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imgSrc,Iy),sS(3),uf(" ",t.name," "),sS(2),VD(t.post);}}function ji(e,o){e&1&&(ya$1(0,"th",66),FN(1," Project Name "),nf());}function Li(e,o){if(e&1&&(ya$1(0,"td",67),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.pname," ");}}function Bi(e,o){e&1&&(ya$1(0,"th",66),FN(1," Status "),nf());}function ki(e,o){if(e&1&&(ya$1(0,"td",47)(1,"span"),FN(2),nf()()),e&2){let t=o.$implicit;sS(),SN($N("rounded-full bg-light-",t.color," text-",t.color," text-xs font-medium px-2 py-1")),sS(),uf(" ",t.status);}}function Oi(e,o){e&1&&(ya$1(0,"th",68),FN(1," Budget "),nf());}function $i(e,o){if(e&1&&(ya$1(0,"td",69),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function Vi(e,o){e&1&&cD(0,"tr",53);}function Ji(e,o){e&1&&cD(0,"tr",54);}var Wi=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"}],Ui=[{id:1,imagePath:"assets/images/products/s6.jpg",pname:"Gaming Console",category:"Electronics",progress:78.5,sales:3.9,status:"low"},{id:2,imagePath:"assets/images/products/s9.jpg",pname:"Leather Purse",category:"Fashion",progress:58.6,sales:3.5,status:"medium"},{id:3,imagePath:"assets/images/products/s7.jpg",pname:"Red Velvate Dress",category:"Womens Fashion",progress:25,sales:3.8,status:"high"},{id:4,imagePath:"assets/images/products/s4.jpg",pname:"Headphone Boat",category:"Electronics",progress:96.3,sales:3.54,status:"critical"}],zi=[{id:1,color:"primary",imagePath:"assets/images/svgs/icon-paypal.svg",pname:"Paypal",category:"Big Brands",price:6235},{id:2,color:"success",imagePath:"assets/images/svgs/icon-office-bag.svg",pname:"Wallet",category:"Bill payment",price:345},{id:3,color:"warning",imagePath:"assets/images/svgs/icon-master-card.svg",pname:"Credit Card",category:"Money reversed",price:2235},{id:4,color:"error",imagePath:"assets/images/svgs/icon-pie.svg",pname:"Refund",category:"Bill Payment",price:32}],Yi=[{imgSrc:"assets/images/profile/user-1.jpg",name:"Micheal Doe",post:"Web Designer",pname:"Elite Admin",status:"Active",color:"success",budget:"3.9"},{imgSrc:"assets/images/profile/user-2.jpg",name:"Andrew McDownland",post:"Project Manager",pname:"Real Homes WP Theme",status:"Pending",color:"warning",budget:"3.9"},{imgSrc:"assets/images/profile/user-3.jpg",name:"Christopher Jamil",post:"Frontend Engineer",pname:"MedicalPro WP Theme",status:"Cancel",color:"error",budget:"3.9"},{imgSrc:"assets/images/profile/user-4.jpg",name:"Mathew Anderson",post:"Content Writer",pname:"Hosting Press HTML",status:"Completed",color:"primary",budget:"3.9"}],st=(()=>{class e{constructor(t){this.codeForTopProjects=et,this.codeForTopProjectsTs=ot,this.codeForBestProduct=tt,this.codeForBestProductTs=nt,this.codeForPaymentGateways=it,this.codeForPaymentGatewaysTs=lt,this.codeForEmployeeTheYear=at,this.codeForEmployeeTheYearTs=rt,this.displayedColumns4=["name","pname","status","budget"],this.dataSource4=new di$1(Yi),this.displayedColumns1=["assigned","name","priority","budget"],this.dataSource1=Wi,this.displayedColumns2=["product","progress","status","sales"],this.dataSource2=Ui,this.displayedColumns3=["product","price"],this.dataSource3=zi,t.observe(["(max-width: 600px)"]).subscribe(s=>{this.displayedColumns4=s.matches?["name","pname","status","budget"]:["name","pname","status","budget"];});}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)(W(yi$1))};}static{this.\u0275cmp=$_({type:e,selectors:[["app-basic-table"]],decls:123,vars:24,consts:[[1,"flex","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],[1,"text-base","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","assigned"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["mat-cell","","class","text-base whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","budget"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matColumnDef","product"],["mat-header-cell","","class","font-semibold text-base mat-subtitle-1 ps-0",4,"matHeaderCellDef"],["matColumnDef","progress"],["mat-header-cell","","class","font-semibold text-base mat-subtitle-1",4,"matHeaderCellDef"],["matColumnDef","status"],["matColumnDef","sales"],["matColumnDef","price"],["mat-header-cell","","class","font-semibold text-base mat-subtitle-1 text-right rtl:text-left",4,"matHeaderCellDef"],["mat-cell","","class","text-base text-right rtl:text-left whitespace-nowrap",4,"matCellDef"],[1,"text-sm","font-normal","block"],["mat-header-cell","","class","font-semibold font-base mat-subtitle-1 ps-0",4,"matHeaderCellDef"],["matColumnDef","pname"],["mat-header-cell","","class","font-semibold font-base mat-subtitle-1",4,"matHeaderCellDef"],["mat-cell","","class","text-sm whitespace-nowrap",4,"matCellDef"],["mat-header-cell","","class","font-semibold font-base mat-subtitle-1 pe-0 text-right rtl:text-left",4,"matHeaderCellDef"],["mat-cell","","class","font-medium text-right rtl:text-left pe-0 whitespace-nowrap",4,"matCellDef"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-base","font-semibold"],[1,"text-xs"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-cell","",1,"text-base","whitespace-nowrap"],["mat-cell","",1,"whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"],["mat-header-row",""],["mat-row",""],["mat-header-cell","",1,"font-semibold","text-base","mat-subtitle-1","ps-0"],["alt","users","width","48",1,"rounded-md",3,"src"],[1,"text-base","mat-subtitle-1","font-semibold"],[1,"text-base"],["mat-header-cell","",1,"font-semibold","text-base","mat-subtitle-1"],["alt","icon",3,"src"],["mat-header-cell","",1,"font-semibold","text-base","mat-subtitle-1","text-right","rtl:text-left"],["mat-cell","",1,"text-base","text-right","rtl:text-left","whitespace-nowrap"],["mat-header-cell","",1,"font-semibold","font-base","mat-subtitle-1","ps-0"],["alt","user","width","40",1,"rounded-full",3,"src"],[1,"mat-subtitle-1","text-sm","font-semibold","m-0"],["mat-header-cell","",1,"font-semibold","font-base","mat-subtitle-1"],["mat-cell","",1,"text-sm","whitespace-nowrap"],["mat-header-cell","",1,"font-semibold","font-base","mat-subtitle-1","pe-0","text-right","rtl:text-left"],["mat-cell","",1,"font-medium","text-right","rtl:text-left","pe-0","whitespace-nowrap"]],template:function(s,r){s&1&&(ya$1(0,"div",0)(1,"app-code-view",1)(2,"h4",2),FN(3," Top Projects "),ya$1(4,"span",3),FN(5,"top new products"),nf()(),ya$1(6,"div",4)(7,"div",5)(8,"table",6),af(9,7),Yv(10,Zt,2,0,"th",8)(11,ei,8,3,"td",9),$a$1(),af(12,10),Yv(13,ti,2,0,"th",11)(14,ii,2,1,"td",12),$a$1(),af(15,13),Yv(16,ai,2,0,"th",11)(17,si,6,5,"td",14),$a$1(),af(18,15),Yv(19,pi,2,0,"th",11)(20,di,2,1,"td",12),$a$1(),Yv(21,ci,1,0,"tr",16)(22,ui,1,0,"tr",17),nf()()(),ya$1(23,"div",18)(24,"pre"),FN(25,"      "),cD(26,"code",19),FN(27,`
    `),nf()(),ya$1(28,"div",20)(29,"pre"),FN(30,"      "),cD(31,"code",21),FN(32,`
    `),nf()()(),ya$1(33,"app-code-view",1)(34,"h4",2),FN(35," Best Products "),ya$1(36,"span",3),FN(37,"Sell new products"),nf()(),ya$1(38,"div",4)(39,"div",5)(40,"table",6),af(41,22),Yv(42,hi,2,0,"th",23)(43,gi,8,3,"td",9),$a$1(),af(44,24),Yv(45,fi,2,0,"th",25)(46,bi,2,1,"td",12),$a$1(),af(47,26),Yv(48,Ci,2,0,"th",25)(49,yi,5,4,"td",14),$a$1(),af(50,27),Yv(51,Mi,2,0,"th",25)(52,Si,2,1,"td",12),$a$1(),Yv(53,Di,1,0,"tr",16)(54,vi,1,0,"tr",17),nf()()(),ya$1(55,"div",18)(56,"pre"),FN(57,"      "),cD(58,"code",19),FN(59,`
    `),nf()(),ya$1(60,"div",20)(61,"pre"),FN(62,"      "),cD(63,"code",21),FN(64,`
    `),nf()()(),ya$1(65,"app-code-view",1)(66,"h4",2),FN(67," Payment Gateways "),ya$1(68,"span",3),FN(69,"Platform For Income"),nf()(),ya$1(70,"div",4)(71,"div",5)(72,"table",6),af(73,22),Yv(74,Ei,2,0,"th",23)(75,Ai,9,7,"td",9),$a$1(),af(76,28),Yv(77,Pi,2,0,"th",29)(78,Hi,2,1,"td",30),$a$1(),Yv(79,Ri,1,0,"tr",16)(80,Ni,1,0,"tr",17),nf()()(),ya$1(81,"div",18)(82,"pre"),FN(83,"      "),cD(84,"code",19),FN(85,`
    `),nf()(),ya$1(86,"div",20)(87,"pre"),FN(88,"      "),cD(89,"code",21),FN(90,`
    `),nf()()(),ya$1(91,"app-code-view",1)(92,"h4",2),FN(93," Employee of the Year "),ya$1(94,"span",31),FN(95,"great work"),nf()(),ya$1(96,"div",4)(97,"div",5)(98,"table",6),af(99,10),Yv(100,Ii,2,0,"th",32)(101,Fi,8,3,"td",9),$a$1(),af(102,33),Yv(103,ji,2,0,"th",34)(104,Li,2,1,"td",35),$a$1(),af(105,26),Yv(106,Bi,2,0,"th",34)(107,ki,3,5,"td",14),$a$1(),af(108,15),Yv(109,Oi,2,0,"th",36)(110,$i,2,1,"td",37),$a$1(),Yv(111,Vi,1,0,"tr",16)(112,Ji,1,0,"tr",17),nf()()(),ya$1(113,"div",18)(114,"pre"),FN(115,"      "),cD(116,"code",19),FN(117,`
    `),nf()(),ya$1(118,"div",20)(119,"pre"),FN(120,"      "),cD(121,"code",21),FN(122,`
    `),nf()()()()),s&2&&(sS(),aD("isTitle",true),sS(7),aD("dataSource",r.dataSource1),sS(13),aD("matHeaderRowDef",r.displayedColumns1),sS(),aD("matRowDefColumns",r.displayedColumns1),sS(4),aD("highlight",r.codeForTopProjects),sS(5),aD("highlightAuto",r.codeForTopProjectsTs),sS(2),aD("isTitle",true),sS(7),aD("dataSource",r.dataSource2),sS(13),aD("matHeaderRowDef",r.displayedColumns2),sS(),aD("matRowDefColumns",r.displayedColumns2),sS(4),aD("highlight",r.codeForBestProduct),sS(5),aD("highlightAuto",r.codeForBestProductTs),sS(2),aD("isTitle",true),sS(7),aD("dataSource",r.dataSource3),sS(7),aD("matHeaderRowDef",r.displayedColumns3),sS(),aD("matRowDefColumns",r.displayedColumns3),sS(4),aD("highlight",r.codeForPaymentGateways),sS(5),aD("highlightAuto",r.codeForPaymentGatewaysTs),sS(2),aD("isTitle",true),sS(7),aD("dataSource",r.dataSource4),sS(13),aD("matHeaderRowDef",r.displayedColumns4),sS(),aD("matRowDefColumns",r.displayedColumns4),sS(4),aD("highlight",r.codeForEmployeeTheYear),sS(5),aD("highlightAuto",r.codeForEmployeeTheYearTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,MI,Ib,Jn$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var pt=`  <div class="flex d-sm-block items-center gap-1 mb-4 mt-4">
      <button mat-flat-button class="mr-2" (click)="addColumn()">
        Add column
      </button>
      <button mat-flat-button class="mr-2 bg-error text-white!" (click)="removeColumn()">
        Remove column
      </button>
      <button mat-flat-button class="bg-secondary text-white!" (click)="shuffle()">
        Shuffle
      </button>
    </div>

    <div class="relative overflow-auto mt-7.5">
      <table mat-table [dataSource]="data" class="min-w-full">
        @for(column of displayedColumns; track column) {
        <ng-container [matColumnDef]="column">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            {{ column | titlecase }}
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 text-sm whitespace-nowrap">
            {{ element[column] }}
          </td>
        </ng-container>
        }

        <tr mat-header-row *matHeaderRowDef="columnsToDisplay"></tr>
        <tr mat-row *matRowDef="let row; columns: columnsToDisplay"></tr>
      </table>
    </div>
`;var dt=`  import { Component, OnInit } from '@angular/core';
    import { MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatButtonModule } from '@angular/material/button';
    import { MatDividerModule } from '@angular/material/divider';

    export interface PeriodicElement {
      name: string;
      position: number;
      weight: number;
      symbol: string;
    }

    const ELEMENT_DATA: PeriodicElement[] = [
      { position: 1, name: 'Hydrogen', weight: 1.0079, symbol: 'H' },
      { position: 2, name: 'Helium', weight: 4.0026, symbol: 'He' },
      { position: 3, name: 'Lithium', weight: 6.941, symbol: 'Li' },
      { position: 4, name: 'Beryllium', weight: 9.0122, symbol: 'Be' },
      { position: 5, name: 'Boron', weight: 10.811, symbol: 'B' },
      { position: 6, name: 'Carbon', weight: 12.0107, symbol: 'C' },
      { position: 7, name: 'Nitrogen', weight: 14.0067, symbol: 'N' },
      { position: 8, name: 'Oxygen', weight: 15.9994, symbol: 'O' },
      { position: 9, name: 'Fluorine', weight: 18.9984, symbol: 'F' },
      { position: 10, name: 'Neon', weight: 20.1797, symbol: 'Ne' },
    ];

    /**
     * @title dynamic table */
     */
    @Component({
        selector: 'app-dynamic-table',
        imports: [MatTableModule, MatCardModule, CommonModule, MatButtonModule],
        templateUrl: './dynamic-table.component.html'
    })
    export class AppDynamicTableComponent {

      displayedColumns: string[] = ['name', 'weight', 'symbol', 'position'];
        columnsToDisplay: string[] = this.displayedColumns.slice();
        data: PeriodicElement[] = ELEMENT_DATA;
      
        addColumn(): void {
          const randomColumn = Math.floor(
            Math.random() * this.displayedColumns.length
          );
          this.columnsToDisplay.push(this.displayedColumns[randomColumn]);
        }
      
        removeColumn(): void {
          if (this.columnsToDisplay.length) {
            this.columnsToDisplay.pop();
          }
        }
      
        shuffle(): void {
          let currentIndex = this.columnsToDisplay.length;
          while (0 !== currentIndex) {
            const randomIndex = Math.floor(Math.random() * currentIndex);
            currentIndex -= 1;
      
            // Swap
            const temp = this.columnsToDisplay[currentIndex];
            this.columnsToDisplay[currentIndex] = this.columnsToDisplay[randomIndex];
            this.columnsToDisplay[randomIndex] = temp;
          }
        }

    }
`;function Qi(e,o){if(e&1&&(ya$1(0,"th",19),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t)," ");}}function qi(e,o){if(e&1&&(ya$1(0,"td",20),FN(1),nf()),e&2){let t=o.$implicit,s=rN().$implicit;sS(),uf(" ",t[s]," ");}}function Ki(e,o){if(e&1&&(af(0,10),Yv(1,Qi,3,3,"th",17)(2,qi,2,1,"td",18),$a$1()),e&2){let t=o.$implicit;aD("matColumnDef",t);}}function Xi(e,o){e&1&&cD(0,"tr",21);}function Zi(e,o){e&1&&cD(0,"tr",22);}var ea=[{position:1,name:"Hydrogen",weight:1.0079,symbol:"H"},{position:2,name:"Helium",weight:4.0026,symbol:"He"},{position:3,name:"Lithium",weight:6.941,symbol:"Li"},{position:4,name:"Beryllium",weight:9.0122,symbol:"Be"},{position:5,name:"Boron",weight:10.811,symbol:"B"},{position:6,name:"Carbon",weight:12.0107,symbol:"C"},{position:7,name:"Nitrogen",weight:14.0067,symbol:"N"},{position:8,name:"Oxygen",weight:15.9994,symbol:"O"},{position:9,name:"Fluorine",weight:18.9984,symbol:"F"},{position:10,name:"Neon",weight:20.1797,symbol:"Ne"}],ct=(()=>{class e{addColumn(){let t=Math.floor(Math.random()*this.displayedColumns.length);this.columnsToDisplay.push(this.displayedColumns[t]);}removeColumn(){this.columnsToDisplay.length&&this.columnsToDisplay.pop();}shuffle(){let t=this.columnsToDisplay.length;for(;t!==0;){let s=Math.floor(Math.random()*t);t-=1;let r=this.columnsToDisplay[t];this.columnsToDisplay[t]=this.columnsToDisplay[s],this.columnsToDisplay[s]=r;}}constructor(){this.codeForDynamicTable=pt,this.codeForDynamicTableTs=dt,this.displayedColumns=["name","weight","symbol","position"],this.columnsToDisplay=this.displayedColumns.slice(),this.data=ea;}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-dynamic-table"]],decls:29,vars:6,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"flex","sm:block","items-center","gap-1","my-4"],["mat-flat-button","",1,"ms-2",3,"click"],["mat-flat-button","",1,"ms-2","bg-error","text-white!",3,"click"],["mat-flat-button","",1,"bg-secondary","ms-2","text-white!",3,"click"],[1,"relative","overflow-auto","mt-8"],["mat-table","",1,"min-w-full",3,"dataSource"],[3,"matColumnDef"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 text-sm whitespace-nowrap",4,"matCellDef"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],["mat-cell","",1,"ps-0","text-sm","whitespace-nowrap"],["mat-header-row",""],["mat-row",""]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Table dynamically changing the columns displayed "),ya$1(3,"span",2),FN(4,"add column dynamically"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"button",5),mD("click",function(){return r.addColumn()}),FN(8," Add column "),nf(),ya$1(9,"button",6),mD("click",function(){return r.removeColumn()}),FN(10," Remove column "),nf(),ya$1(11,"button",7),mD("click",function(){return r.shuffle()}),FN(12," Shuffle "),nf()(),ya$1(13,"div",8)(14,"table",9),UM(15,Ki,3,1,"ng-container",10,HM),Yv(17,Xi,1,0,"tr",11)(18,Zi,1,0,"tr",12),nf()()(),ya$1(19,"div",13)(20,"pre"),FN(21,"      "),cD(22,"code",14),FN(23,`
    `),nf()(),ya$1(24,"div",15)(25,"pre"),FN(26,"      "),cD(27,"code",16),FN(28,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(14),aD("dataSource",r.data),sS(),$M(r.displayedColumns),sS(2),aD("matHeaderRowDef",r.columnsToDisplay),sS(),aD("matRowDefColumns",r.columnsToDisplay),sS(4),aD("highlight",r.codeForDynamicTable),sS(5),aD("highlightAuto",r.codeForDynamicTableTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,Ib,MI,Qf,Kf,oe,he,le,_,yx],encapsulation:2});}}return e})();var ut=`  <div class="relative overflow-auto">
      <table class="min-w-full expand-table" mat-table [dataSource]="dataSource" multiTemplateDataRows>
        @for(column of columnsToDisplay; track column) {
        <ng-container matColumnDef="{{ column }}">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm px-6 ps-0">
            {{ column | titlecase }}
          </th>
          <td mat-cell *matCellDef="let element" class="px-6 text-sm ps-0 whitespace-nowrap md:whitespace-normal">
            {{ element[column] }}
          </td>
        </ng-container>
        }

        <ng-container matColumnDef="expand">
          <th mat-header-cell *matHeaderCellDef aria-label="row actions">
            &nbsp;
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap md:whitespace-normal">
            <button mat-icon-button aria-label="expand row" (click)="
                expandedElement = expandedElement === element ? null : element;
                $event.stopPropagation()
              ">
              @if(expandedElement !== element) {
              <mat-icon>keyboard_arrow_down</mat-icon>
              } @if(expandedElement === element) {
              <mat-icon>keyboard_arrow_up</mat-icon>
              }
            </button>
          </td>
        </ng-container>

        <!-- Expanded Content Column - The detail row is made up of this one column that spans across all columns -->
        <ng-container matColumnDef="expandedDetail">
          <td mat-cell *matCellDef="let element" [attr.colspan]="columnsToDisplay.length" class="whitespace-nowrap md:whitespace-normal">
            <div [@detailExpand]="
                element === expandedElement ? 'expanded' : 'collapsed'
              ">
              <div class="p-15 rounded-md border border-border mb-4 mx-5">
                <div class="flex items-center gap-3 ">
                  <span
                    class="bg-light-primary text-primary size-12! rounded-md font-semibold flex items-center justify-center">
                    {{ element.symbol }}
                  </span>
                  <div>
                    <div class="text-sm font-semibold mat-subtitle-1">
                      {{ element.name }}
                    </div>
                    <div class="text-sm">{{ element.project }}</div>
                  </div>
                </div>

                <div class="text-sm mt-2">
                  {{ element.description }}
                </div>
              </div>
            </div>
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="columnsToDisplayWithExpand"></tr>
        <tr mat-row *matRowDef="let element; columns: columnsToDisplayWithExpand" class="example-element-row"
          [class.example-expanded-row]="expandedElement === element" (click)="
            expandedElement = expandedElement === element ? null : element
          "></tr>
        <tr mat-row *matRowDef="let row; columns: ['expandedDetail']" class="example-detail-row"></tr>
      </table>
    </div>
`;var ht=`  import { Component, OnInit } from '@angular/core';
    import { animate, state, style, transition, trigger} from '@angular/animations';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatTableModule } from '@angular/material/table';
    import { MatIconModule } from '@angular/material/icon';
    import { MatButtonModule } from '@angular/material/button';
    import { MatDividerModule } from '@angular/material/divider';


    export interface PeriodicElement {
      name: string;
      position: string;
      id: number;
      project: string;
      symbol: string;
      description: string;
    }
    
    const ELEMENT_DATA: PeriodicElement[] = [
      {
        id: 1,
        position: 'Front end Developer',
        name: 'Andrew McDownland',
        project: 'Elite Admin',
        symbol: 'H',
        description: 'Hydrogen is a chemical element with symbol H and atomic number 1. With a standard
            atomic weight of 1.008, hydrogen is the lightest element on the periodic table.',
      },
      {
        id: 2,
        position: 'Web Designer',
        name: 'Helium',
        project: 'Real Homes Theme',
        symbol: 'He',
        description: 'Helium is a chemical element with symbol He and atomic number 2. It is a
            colorless, odorless, tasteless, non-toxic, inert, monatomic gas, the first in the noble gas
            group in the periodic table. Its boiling point is the lowest among all the elements.',
      },
      {
        id: 3,
        position: 'Project Manager',
        name: 'Lithium',
        project: 'MedicalPro Theme',
        symbol: 'Li',
        description: 'Lithium is a chemical element with symbol Li and atomic number 3. It is a soft,
            silvery-white alkali metal. Under standard conditions, it is the lightest metal and the
            lightest solid element.',
      },
      {
        id: 4,
        position: 'Medical Assistant',
        name: 'Beryllium',
        project: 'Hosting Press HTML	',
        symbol: 'Be',
        description: 'Beryllium is a chemical element with symbol Be and atomic number 4. It is a
            relatively rare element in the universe, usually occurring as a product of the spallation of
            larger atomic nuclei that have collided with cosmic rays.',
      },
      {
        id: 5,
        position: 'Librarian',
        name: 'Boron',
        project: 'Flexy Admin',
        symbol: 'B',
        description: 'Boron is a chemical element with symbol B and atomic number 5. Produced entirely
            by cosmic ray spallation and supernovae and not by stellar nucleosynthesis, it is a
            low-abundance element in the Solar system and in the Earth's crust.',
      },
      {
        id: 6,
        position: 'Account Executive',
        name: 'Carbon',
        project: 'Ample Admin',
        symbol: 'C',
        description: 'Carbon is a chemical element with symbol C and atomic number 6. It is nonmetallic
            and tetravalent\u2014making four electrons available to form covalent chemical bonds. It belongs
            to group 14 of the periodic table.',
      },
      {
        id: 7,
        position: 'President of Sales',
        name: 'Nitrogen',
        project: 'MaterialM',
        symbol: 'N',
        description: 'Nitrogen is a chemical element with symbol N and atomic number 7. It was first
            discovered and isolated by Scottish physician Daniel Rutherford in 1772.',
      },
      {
        id: 8,
        position: 'Dog Trainer',
        name: 'Oxygen',
        project: 'MaterialPro Admin',
        symbol: 'O',
        description: 'Oxygen is a chemical element with symbol O and atomic number 8. It is a member of
             the chalcogen group on the periodic table, a highly reactive nonmetal, and an oxidizing
             agent that readily forms oxides with most elements as well as with other compounds.',
      },
      {
        id: 9,
        position: 'Web Designer',
        name: 'Fluorine',
        project: 'Adminpro Admin',
        symbol: 'F',
        description: 'Fluorine is a chemical element with symbol F and atomic number 9. It is the
            lightest halogen and exists as a highly toxic pale yellow diatomic gas at standard
            conditions.',
      },
      {
        id: 10,
        position: 'Account Executive',
        name: 'Neon',
        project: 'SEO Debate',
        symbol: 'Ne',
        description: 'Neon is a chemical element with symbol Ne and atomic number 10. It is a noble gas.
            Neon is a colorless, odorless, inert monatomic gas under standard conditions, with about
            two-thirds the density of air.',
      },
    ];

    /**
     * @title expand table */
     */
    @Component({
    selector: 'app-expand-table',
      imports: [
        MatCardModule,
        MatTableModule,
        MatIconModule,
        MatButtonModule,
        CommonModule,
        MatDividerModule,
        Highlight,
        HighlightAuto,
        HighlightLineNumbers,
        AppCodeViewComponent,
      ],
      templateUrl: './expand-table.component.html',
      styleUrls: ['./expand-table.component.scss'],
      animations: [
        trigger('detailExpand', [
          state('collapsed', style({ height: '0px', minHeight: '0' })),
          state('expanded', style({ height: '*' })),
          transition(
            'expanded <=> collapsed',
            animate('225ms cubic-bezier(0.4, 0.0, 0.2, 1)')
          ),
        ]),
      ],
    })
    export class AppExpandTableComponent {

      dataSource = ELEMENT_DATA;
      columnsToDisplay = ['id', 'name', 'project', 'symbol', 'position'];
      columnsToDisplayWithExpand = [...this.columnsToDisplay, 'expand'];
      expandedElement: PeriodicElement | null = null;

    }
`;var ia=()=>["expandedDetail"];function aa(e,o){if(e&1&&(ya$1(0,"th",20),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t)," ");}}function oa(e,o){if(e&1&&(ya$1(0,"td",21),FN(1),nf()),e&2){let t=o.$implicit,s=rN().$implicit;sS(),uf(" ",t[s]," ");}}function na(e,o){if(e&1&&(af(0,6),Yv(1,aa,3,3,"th",18)(2,oa,2,1,"td",19),$a$1()),e&2){let t=o.$implicit;aD("matColumnDef",HN(t));}}function la(e,o){e&1&&(ya$1(0,"th",22),FN(1," \xA0 "),nf());}function ra(e,o){e&1&&(ya$1(0,"mat-icon"),FN(1,"keyboard_arrow_down"),nf());}function ma(e,o){e&1&&(ya$1(0,"mat-icon"),FN(1,"keyboard_arrow_up"),nf());}function sa(e,o){if(e&1){let t=QM();ya$1(0,"td",23)(1,"button",24),mD("click",function(r){let _=kh(t).$implicit,Q=rN();return Q.expandedElement=Q.expandedElement===_?null:_,Ph(r.stopPropagation())}),jM(2,ra,2,0,"mat-icon"),jM(3,ma,2,0,"mat-icon"),nf()();}if(e&2){let t=o.$implicit,s=rN();sS(2),BM(s.expandedElement!==t?2:-1),sS(),BM(s.expandedElement===t?3:-1);}}function pa(e,o){if(e&1&&(ya$1(0,"td",23)(1,"div",25)(2,"div",26)(3,"div",27)(4,"span",28),FN(5),nf(),ya$1(6,"div")(7,"div",29),FN(8),nf(),ya$1(9,"div",30),FN(10),nf()()(),ya$1(11,"div",31),FN(12),nf()()()()),e&2){let t=o.$implicit,s=rN();sD("colspan",s.columnsToDisplay.length),sS(),MD("expanded",t===s.expandedElement),sS(4),uf(" ",t.symbol," "),sS(3),uf(" ",t.name," "),sS(2),VD(t.project),sS(2),uf(" ",t.description," ");}}function da(e,o){e&1&&cD(0,"tr",32);}function ca(e,o){if(e&1){let t=QM();ya$1(0,"tr",33),mD("click",function(){let r=kh(t).$implicit,_=rN();return Ph(_.expandedElement=_.expandedElement===r?null:r)}),nf();}if(e&2){let t=o.$implicit,s=rN();MD("example-expanded-row",s.expandedElement===t);}}function ua(e,o){e&1&&cD(0,"tr",34);}var ha=[{id:1,position:"Front end Developer",name:"Andrew McDownland",project:"Elite Admin",symbol:"H",description:`Hydrogen is a chemical element with symbol H and atomic number 1. With a standard
        atomic weight of 1.008, hydrogen is the lightest element on the periodic table.`},{id:2,position:"Web Designer",name:"Helium",project:"Real Homes Theme",symbol:"He",description:`Helium is a chemical element with symbol He and atomic number 2. It is a
        colorless, odorless, tasteless, non-toxic, inert, monatomic gas, the first in the noble gas
        group in the periodic table. Its boiling point is the lowest among all the elements.`},{id:3,position:"Project Manager",name:"Lithium",project:"MedicalPro Theme",symbol:"Li",description:`Lithium is a chemical element with symbol Li and atomic number 3. It is a soft,
        silvery-white alkali metal. Under standard conditions, it is the lightest metal and the
        lightest solid element.`},{id:4,position:"Medical Assistant",name:"Beryllium",project:"Hosting Press HTML	",symbol:"Be",description:`Beryllium is a chemical element with symbol Be and atomic number 4. It is a
        relatively rare element in the universe, usually occurring as a product of the spallation of
        larger atomic nuclei that have collided with cosmic rays.`},{id:5,position:"Librarian",name:"Boron",project:"Flexy Admin",symbol:"B",description:`Boron is a chemical element with symbol B and atomic number 5. Produced entirely
        by cosmic ray spallation and supernovae and not by stellar nucleosynthesis, it is a
        low-abundance element in the Solar system and in the Earth's crust.`},{id:6,position:"Account Executive",name:"Carbon",project:"Ample Admin",symbol:"C",description:`Carbon is a chemical element with symbol C and atomic number 6. It is nonmetallic
        and tetravalent\u2014making four electrons available to form covalent chemical bonds. It belongs
        to group 14 of the periodic table.`},{id:7,position:"President of Sales",name:"Nitrogen",project:"MaterialM",symbol:"N",description:`Nitrogen is a chemical element with symbol N and atomic number 7. It was first
        discovered and isolated by Scottish physician Daniel Rutherford in 1772.`},{id:8,position:"Dog Trainer",name:"Oxygen",project:"MaterialPro Admin",symbol:"O",description:`Oxygen is a chemical element with symbol O and atomic number 8. It is a member of
         the chalcogen group on the periodic table, a highly reactive nonmetal, and an oxidizing
         agent that readily forms oxides with most elements as well as with other compounds.`},{id:9,position:"Web Designer",name:"Fluorine",project:"Adminpro Admin",symbol:"F",description:`Fluorine is a chemical element with symbol F and atomic number 9. It is the
        lightest halogen and exists as a highly toxic pale yellow diatomic gas at standard
        conditions.`},{id:10,position:"Account Executive",name:"Neon",project:"SEO Debate",symbol:"Ne",description:`Neon is a chemical element with symbol Ne and atomic number 10. It is a noble gas.
        Neon is a colorless, odorless, inert monatomic gas under standard conditions, with about
        two-thirds the density of air.`}],gt=(()=>{class e{constructor(){this.codeForExpandTable=ut,this.codeForExpandTableTs=ht,this.dataSource=ha,this.columnsToDisplay=["id","name","project","symbol","position"],this.columnsToDisplayWithExpand=[...this.columnsToDisplay,"expand"],this.expandedElement=null;}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-expand-table"]],decls:28,vars:8,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["mat-table","","multiTemplateDataRows","",1,"min-w-full","expand-table",3,"dataSource"],[3,"matColumnDef"],["matColumnDef","expand"],["mat-header-cell","","aria-label","row actions",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap md:whitespace-normal",4,"matCellDef"],["matColumnDef","expandedDetail"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","","class","example-element-row",3,"example-expanded-row","click",4,"matRowDef","matRowDefColumns"],["mat-row","","class","example-detail-row",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm px-6 ps-0",4,"matHeaderCellDef"],["mat-cell","","class","px-6 text-sm ps-0 border-b-0! whitespace-nowrap md:whitespace-normal",4,"matCellDef"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","px-6","ps-0"],["mat-cell","",1,"px-6","text-sm","ps-0","border-b-0!","whitespace-nowrap","md:whitespace-normal"],["mat-header-cell","","aria-label","row actions"],["mat-cell","",1,"whitespace-nowrap","md:whitespace-normal"],["mat-icon-button","","aria-label","expand row",3,"click"],[1,"detail-row-wrapper"],[1,"p-4","rounded-md","border","border-border","mb-4","mx-5"],[1,"flex","items-center","gap-3"],[1,"bg-light-primary","text-primary","size-12!","rounded-md","font-semibold","flex","items-center","justify-center"],[1,"text-sm","font-semibold","mat-subtitle-1"],[1,"text-sm"],[1,"text-sm","mt-2"],["mat-header-row",""],["mat-row","",1,"example-element-row",3,"click"],["mat-row","",1,"example-detail-row"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Table with expandable rows "),ya$1(3,"span",2),FN(4,"expandable rows here"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),UM(8,na,3,2,"ng-container",6,HM),af(10,7),Yv(11,la,2,0,"th",8)(12,sa,4,2,"td",9),$a$1(),af(13,10),Yv(14,pa,13,7,"td",9),$a$1(),Yv(15,da,1,0,"tr",11)(16,ca,1,2,"tr",12)(17,ua,1,0,"tr",13),nf()()(),ya$1(18,"div",14)(19,"pre"),FN(20,"      "),cD(21,"code",15),FN(22,`
    `),nf()(),ya$1(23,"div",16)(24,"pre"),FN(25,"      "),cD(26,"code",17),FN(27,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(),$M(r.columnsToDisplay),sS(7),aD("matHeaderRowDef",r.columnsToDisplayWithExpand),sS(),aD("matRowDefColumns",r.columnsToDisplayWithExpand),sS(),aD("matRowDefColumns",KN(7,ia)),sS(4),aD("highlight",r.codeForExpandTable),sS(5),aD("highlightAuto",r.codeForExpandTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,ya$2,ka,Qf,Ad,MI,Jn$1,oe,he,le,_,yx],styles:["table[_ngcontent-%COMP%]{width:100%}tr.example-detail-row[_ngcontent-%COMP%]{height:0}.mdc-data-table__cell[_ngcontent-%COMP%], .mdc-data-table__header-cell[_ngcontent-%COMP%]{padding:0!important}.example-element-row[_ngcontent-%COMP%]   td[_ngcontent-%COMP%]{border-bottom-width:0}.detail-row-wrapper[_ngcontent-%COMP%]{display:grid;grid-template-rows:0fr;transition:grid-template-rows 225ms cubic-bezier(.4,0,.2,1)}.detail-row-wrapper[_ngcontent-%COMP%] > div[_ngcontent-%COMP%]{overflow:hidden;min-height:0}.detail-row-wrapper.expanded[_ngcontent-%COMP%]{grid-template-rows:1fr}"]});}}return e})();var ft=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="transactions" class="min-w-full">
        <!-- Item Column -->
        <ng-container matColumnDef="item">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base pl-0">
            Item
          </th>
          <td mat-cell *matCellDef="let transaction" class="pl-0 whitespace-nowrap">
            <div class="flex items-center gap-3 ">
              <img [src]="transaction.img" alt="product" width="45" class="rounded-md" />
              <span class="text-base font-semibold">{{ transaction.item }} </span>
            </div>
          </td>
          <td mat-footer-cell *matFooterCellDef class="pl-0 font-semibold whitespace-nowrap">Total</td>
        </ng-container>

        <!-- Cost Column -->
        <ng-container matColumnDef="cost">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
            Cost
          </th>
          <td mat-cell *matCellDef="let transaction" class="whitespace-nowrap">
            {{ transaction.cost | currency }}
          </td>
          <td mat-footer-cell *matFooterCellDef class="whitespace-nowrap">
            {{ getTotalCost() | currency }}
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>
        <tr mat-footer-row *matFooterRowDef="displayedColumns"></tr>
      </table>
    </div>
`;var bt=`  import { Component, OnInit } from '@angular/core';
    import { CommonModule } from '@angular/common';
    import { MatTableModule } from '@angular/material/table';
    import { MatCardModule } from '@angular/material/card';
    import { MatDividerModule } from '@angular/material/divider';


    export interface Transaction {
      item: string;
      img: string;
      cost: number;
    }

    const ELEMENT_DATA: productsData[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
    ];

    /**
     * @title expand table */
     */
    @Component({
    selector: 'app-footer-row-table',
      imports: [MatTableModule, MatCardModule, CommonModule, MatDividerModule,
        Highlight,
        HighlightAuto,
        HighlightLineNumbers,
        AppCodeViewComponent,
      ],
      templateUrl: './footer-row-table.component.html',
      styleUrls: ['./footer-row-table.component.scss'],
    })
    export class AppFooterRowTableComponent {

      displayedColumns: string[] = ['item', 'cost'];
        transactions: Transaction[] = [
          { img: '/assets/images/products/s1.jpg', item: 'Beach ball', cost: 4 },
          { img: '/assets/images/products/s2.jpg', item: 'Towel', cost: 5 },
          { img: '/assets/images/products/s3.jpg', item: 'Frisbee', cost: 2 },
          { img: '/assets/images/products/s4.jpg', item: 'Sunscreen', cost: 4 },
          { img: '/assets/images/products/s5.jpg', item: 'Cooler', cost: 25 },
          { img: '/assets/images/products/s6.jpg', item: 'Swim suit', cost: 15 },
        ];
      
        /** Gets the total cost of all transactions. */
        getTotalCost() {
          return this.transactions
            .map((t) => t.cost)
            .reduce((acc, value) => acc + value, 0);
        }

    }
`;function ga(e,o){e&1&&(ya$1(0,"th",21),FN(1," Item "),nf());}function fa(e,o){if(e&1&&(ya$1(0,"td",22)(1,"div",23),cD(2,"img",24),ya$1(3,"span",25),FN(4),nf()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.img,Iy),sS(2),uf("",t.item," ");}}function ba(e,o){e&1&&(ya$1(0,"td",26),FN(1,"Total"),nf());}function Ca(e,o){e&1&&(ya$1(0,"th",27),FN(1," Cost "),nf());}function xa(e,o){if(e&1&&(ya$1(0,"td",28),FN(1),sA(2,"currency"),nf()),e&2){let t=o.$implicit;sS(),uf(" ",cA(2,1,t.cost)," ");}}function _a(e,o){if(e&1&&(ya$1(0,"td",29),FN(1),sA(2,"currency"),nf()),e&2){let t=rN();sS(),uf(" ",cA(2,1,t.getTotalCost())," ");}}function Ta(e,o){e&1&&cD(0,"tr",30);}function wa(e,o){e&1&&cD(0,"tr",31);}function ya(e,o){e&1&&cD(0,"tr",32);}var Ct=(()=>{class e{getTotalCost(){return this.transactions.map(t=>t.cost).reduce((t,s)=>t+s,0)}constructor(){this.codeForFooterRowTable=ft,this.codeForFooterRowTableTs=bt,this.displayedColumns=["item","cost"],this.transactions=[{img:"/assets/images/products/s1.jpg",item:"Beach ball",cost:4},{img:"/assets/images/products/s2.jpg",item:"Towel",cost:5},{img:"/assets/images/products/s3.jpg",item:"Frisbee",cost:2},{img:"/assets/images/products/s4.jpg",item:"Sunscreen",cost:4},{img:"/assets/images/products/s5.jpg",item:"Cooler",cost:25},{img:"/assets/images/products/s6.jpg",item:"Swim suit",cost:15}];}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-footer-row-table"]],decls:29,vars:7,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","item"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["mat-footer-cell","","class","ps-0 font-semibold whitespace-nowrap",4,"matFooterCellDef"],["matColumnDef","cost"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["mat-footer-cell","","class","whitespace-nowrap",4,"matFooterCellDef"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["mat-footer-row","",4,"matFooterRowDef"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center","gap-3"],["alt","product","width","45",1,"rounded-md",3,"src"],[1,"text-base","font-semibold"],["mat-footer-cell","",1,"ps-0","font-semibold","whitespace-nowrap"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-cell","",1,"whitespace-nowrap"],["mat-footer-cell","",1,"whitespace-nowrap"],["mat-header-row",""],["mat-row",""],["mat-footer-row",""]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Footer Row table "),ya$1(3,"span",2),FN(4,"total is avail at footer"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),af(8,6),Yv(9,ga,2,0,"th",7)(10,fa,5,2,"td",8)(11,ba,2,0,"td",9),$a$1(),af(12,10),Yv(13,Ca,2,0,"th",11)(14,xa,3,3,"td",12)(15,_a,3,3,"td",13),$a$1(),Yv(16,Ta,1,0,"tr",14)(17,wa,1,0,"tr",15)(18,ya,1,0,"tr",16),nf()()(),ya$1(19,"div",17)(20,"pre"),FN(21,"      "),cD(22,"code",18),FN(23,`
    `),nf()(),ya$1(24,"div",19)(25,"pre"),FN(26,"      "),cD(27,"code",20),FN(28,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.transactions),sS(9),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("matFooterRowDef",r.displayedColumns),sS(4),aD("highlight",r.codeForFooterRowTable),sS(5),aD("highlightAuto",r.codeForFooterRowTableTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,cr,pr,mr,ur,hr,gr,vr,yr,Ib,MI,Jn$1,oe,he,le,_,bx],encapsulation:2});}}return e})();var xt=`  <div class="example-container">
      @if(isLoadingResults || isRateLimitReached) {
      <div class="example-loading-shade absolute top-0 left-0 bottom-[56px] right-0 bg-black/15 z-1 flex items-center justify-center">
        @if(isLoadingResults) {
        <mat-spinner></mat-spinner>
        } @if(isRateLimitReached) {
        <div class="example-rate-limit-reached text-(--mat-sys-error) max-w-[360px] text-center">
          GitHub's API rate limit has been reached. It will be reset in one
          minute.
        </div>
        }
      </div>
      }

      <div class="example-table-container relative max-h-[500px] overflow-auto">
        <table mat-table [dataSource]="data" class="example-table min-w-full" matSort matSortActive="created"
          matSortDisableClear matSortDirection="desc">
          <!-- Number Column -->
          <ng-container matColumnDef="number">
            <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
              #
            </th>
            <td class="whitespace-nowrap" mat-cell *matCellDef="let row">{{ row.number }}</td>
          </ng-container>

          <!-- Title Column -->
          <ng-container matColumnDef="title">
            <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
              Title
            </th>
            <td class="whitespace-nowrap" mat-cell *matCellDef="let row">
              {{ row.title.slice(0, 50) }}...
            </td>
          </ng-container>

          <!-- State Column -->
          <ng-container matColumnDef="state">
            <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
              State
            </th>
            <td class="whitespace-nowrap" mat-cell *matCellDef="let row">
              <span class="bg-light-primary text-primary rounded-full px-2 py-1 text-xs font-medium">
                {{ row.state }}
              </span>
            </td>
          </ng-container>

          <!-- Created Column -->
          <ng-container matColumnDef="created">
            <th mat-header-cell *matHeaderCellDef mat-sort-header disableClear
              class="font-semibold mat-subtitle-1 text-base ps-0">
              Created
            </th>
            <td mat-cell *matCellDef="let row" class="ps-0 whitespace-nowrap">
              <div class="flex items-center gap-2 shrink-0">
                <i-tabler name="calendar-event" class="size-4.5!"></i-tabler>{{ row.created_at | date }}
              </div>
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
          <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>
        </table>
      </div>

      <mat-paginator [length]="resultsLength" [pageSize]="30"></mat-paginator>
    </div>
`;var _t=`  import { HttpClient } from '@angular/common/http';
    import { Component, ViewChild } from '@angular/core';
    import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
    import { MatSort, MatSortModule } from '@angular/material/sort';
    import { merge, Observable, of as observableOf } from 'rxjs';
    import { catchError, map, startWith, switchMap } from 'rxjs/operators';
    import { CommonModule } from '@angular/common';
    import { TablerIconComponent } from 'angular-tabler-icons';
    import { MatTableModule } from '@angular/material/table';
    import { MatCardModule } from '@angular/material/card';
    import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
    import { MatDividerModule } from '@angular/material/divider';


    export interface GithubApi {
      items: GithubIssue[];
      total_count: number;
    }
    
    export interface GithubIssue {
      created_at: string;
      number: string;
      state: string;
      title: string;
    }
    
    /** An example database that the data source uses to retrieve data for the table. */
    export class ExampleHttpDatabase {
      // tslint:disable-next-line - Disables all
      constructor(private _httpClient: HttpClient) {}
    
      getRepoIssues(
        sort: string,
        order: string,
        page: number
      ): Observable<GithubApi> {
        const href = 'https://api.github.com/search/issues';
        const requestUrl = {href}?q=repo:angular/components&sort={sort}&order={order}&page={
          page + 1
        };
    
        return this._httpClient.get<GithubApi>(requestUrl);
      }
    }

    /**
     * @title expand table */
     */
    @Component({
    selector: 'app-footer-row-table',
      selector: 'app-http-table',
        imports: [
          MatTableModule,
          MatCardModule,
          MatPaginatorModule,
          MatProgressSpinnerModule,
          CommonModule,
          TablerIconComponent,
          MatSortModule,
          MatDividerModule,
        ],
        templateUrl: './http-table.component.html',
        styleUrls: ['./http-table.component.scss'],
    })
    export class AppHttpTableComponent {

      displayedColumns: string[] = ['created', 'state', 'number', 'title'];
        exampleDatabase: ExampleHttpDatabase | null = null;
        data: GithubIssue[] = [];
      
        resultsLength = 0;
        isLoadingResults = true;
        isRateLimitReached = false;
      
        @ViewChild(MatPaginator) paginator: MatPaginator = Object.create(null);
        @ViewChild(MatSort) sort: MatSort = Object.create(null);
        // tslint:disable-next-line - Disables all
        constructor(private _httpClient: HttpClient) {}
      
        ngAfterViewInit(): void {
          this.exampleDatabase = new ExampleHttpDatabase(this._httpClient);
      
          // If the user changes the sort order, reset back to the first page.
          this.sort.sortChange.subscribe(() => (this.paginator.pageIndex = 0));
      
          merge(this.sort.sortChange, this.paginator.page)
            .pipe(
              startWith({}),
              switchMap(() => {
                this.isLoadingResults = true;
                // tslint:disable-next-line - Disables all
                return this.exampleDatabase!.getRepoIssues(
                  this.sort.active,
                  this.sort.direction,
                  this.paginator.pageIndex
                );
              }),
              map((data) => {
                // Flip flag to show that loading has finished.
                this.isLoadingResults = false;
                this.isRateLimitReached = false;
                this.resultsLength = data.total_count;
      
                return data.items;
              }),
              catchError(() => {
                this.isLoadingResults = false;
                // Catch if the GitHub API has reached its rate limit. Return empty data.
                this.isRateLimitReached = true;
                return observableOf([]);
              })
            )
            .subscribe((data) => (this.data = data));
        }

    }
`;function Sa(e,o){e&1&&cD(0,"mat-spinner");}function Da(e,o){e&1&&(ya$1(0,"div",23),FN(1," GitHub's API rate limit has been reached. It will be reset in one minute. "),nf());}function va(e,o){if(e&1&&(ya$1(0,"div",5),jM(1,Sa,1,0,"mat-spinner"),jM(2,Da,2,0,"div",23),nf()),e&2){let t=rN();sS(),BM(t.isLoadingResults?1:-1),sS(),BM(t.isRateLimitReached?2:-1);}}function Ea(e,o){e&1&&(ya$1(0,"th",24),FN(1," # "),nf());}function Aa(e,o){if(e&1&&(ya$1(0,"td",25),FN(1),nf()),e&2){let t=o.$implicit;sS(),VD(t.number);}}function Pa(e,o){e&1&&(ya$1(0,"th",24),FN(1," Title "),nf());}function Ha(e,o){if(e&1&&(ya$1(0,"td",25),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.title.slice(0,50),"... ");}}function Ra(e,o){e&1&&(ya$1(0,"th",24),FN(1," State "),nf());}function Na(e,o){if(e&1&&(ya$1(0,"td",25)(1,"span",26),FN(2),nf()()),e&2){let t=o.$implicit;sS(2),uf(" ",t.state," ");}}function Ia(e,o){e&1&&(ya$1(0,"th",27),FN(1," Created "),nf());}function Fa(e,o){if(e&1&&(ya$1(0,"td",28)(1,"div",29),cD(2,"i-tabler",30),FN(3),sA(4,"date"),nf()()),e&2){let t=o.$implicit;sS(3),uf("",cA(4,1,t.created_at)," ");}}function ja(e,o){e&1&&cD(0,"tr",31);}function La(e,o){e&1&&cD(0,"tr",32);}var wt=(()=>{class e{constructor(t){this._httpClient=t,this.codeForHttpRowTable=xt,this.codeForHttpRowTableTs=_t,this.displayedColumns=["created","state","number","title"],this.exampleDatabase=null,this.data=[],this.resultsLength=0,this.isLoadingResults=true,this.isRateLimitReached=false,this.paginator=Object.create(null),this.sort=Object.create(null);}ngAfterViewInit(){this.exampleDatabase=new Pe(this._httpClient),this.sort.sortChange.subscribe(()=>this.paginator.pageIndex=0),Kw(this.sort.sortChange,this.paginator.page).pipe(eh({}),ru(()=>(this.isLoadingResults=true,this.exampleDatabase.getRepoIssues(this.sort.active,this.sort.direction,this.paginator.pageIndex))),Ce(t=>(this.isLoadingResults=false,this.isRateLimitReached=false,this.resultsLength=t.total_count,t.items)),Kc(()=>(this.isLoadingResults=false,this.isRateLimitReached=true,yo$1([])))).subscribe(t=>this.data=t);}static{this.\u0275fac=function(s){return new(s||e)(W(YI))};}static{this.\u0275cmp=$_({type:e,selectors:[["app-http-table"]],viewQuery:function(s,r){if(s&1&&ED(Fi$1,5)(Qi$1,5),s&2){let _;cN(_=uN())&&(r.paginator=_.first),cN(_=uN())&&(r.sort=_.first);}},decls:35,vars:9,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"example-container"],[1,"example-loading-shade","absolute","top-0","left-0","bottom-[56px]","right-0","bg-black/15","z-1","flex","items-center","justify-center"],[1,"example-table-container","relative","max-h-[500px]","overflow-auto"],["mat-table","","matSort","","matSortActive","created","matSortDisableClear","","matSortDirection","desc",1,"example-table","min-w-full",3,"dataSource"],["matColumnDef","number"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["class","whitespace-nowrap","mat-cell","",4,"matCellDef"],["matColumnDef","title"],["matColumnDef","state"],["matColumnDef","created"],["mat-header-cell","","mat-sort-header","","disableClear","","class","font-semibold mat-subtitle-1 text-base ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],[3,"length","pageSize"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"example-rate-limit-reached","text-(--mat-sys-error)","max-w-[360px]","text-center"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-cell","",1,"whitespace-nowrap"],[1,"bg-light-primary","text-primary","rounded-full","px-2","py-1","text-xs","font-medium"],["mat-header-cell","","mat-sort-header","","disableClear","",1,"font-semibold","mat-subtitle-1","text-base","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center","gap-2","shrink-0"],["name","calendar-event",1,"size-4.5!"],["mat-header-row",""],["mat-row",""]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," HTTP table "),ya$1(3,"span",2),FN(4,"get data with http"),nf()(),ya$1(5,"div",3)(6,"div",4),jM(7,va,3,2,"div",5),ya$1(8,"div",6)(9,"table",7),af(10,8),Yv(11,Ea,2,0,"th",9)(12,Aa,2,1,"td",10),$a$1(),af(13,11),Yv(14,Pa,2,0,"th",9)(15,Ha,2,1,"td",10),$a$1(),af(16,12),Yv(17,Ra,2,0,"th",9)(18,Na,3,1,"td",10),$a$1(),af(19,13),Yv(20,Ia,2,0,"th",14)(21,Fa,5,3,"td",15),$a$1(),Yv(22,ja,1,0,"tr",16)(23,La,1,0,"tr",17),nf()(),cD(24,"mat-paginator",18),nf()(),ya$1(25,"div",19)(26,"pre"),FN(27,"      "),cD(28,"code",20),FN(29,`
    `),nf()(),ya$1(30,"div",21)(31,"pre"),FN(32,"      "),cD(33,"code",22),FN(34,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),BM(r.isLoadingResults||r.isRateLimitReached?7:-1),sS(2),aD("dataSource",r.data),sS(13),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("length",r.resultsLength)("pageSize",30),sS(4),aD("highlight",r.codeForHttpRowTable),sS(5),aD("highlightAuto",r.codeForHttpRowTableTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,Ib,to$1,Fi$1,En$1,In$1,MI,S,Wo$1,Qi$1,Uo$1,Jn$1,oe,he,le,_,Ex],encapsulation:2});}}return e})(),Pe=class{constructor(o){this._httpClient=o;}getRepoIssues(o,t,s){let _=`https://api.github.com/search/issues?q=repo:angular/components&sort=${o}&order=${t}&page=${s+1}`;return this._httpClient.get(_)}};var yt=`  <div class="relative overflow-auto mt-7.5">
      <mat-table class="min-w-full" [dataSource]="dataSource" matSort>
        <!-- ID Column -->
        <ng-container matColumnDef="id">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold mat-subtitle-1 text-base pl-0">
            ID
          </mat-header-cell>
          <mat-cell *matCellDef="let row" class="pl-0 whitespace-nowrap">
            {{ row.id }}
          </mat-cell>
        </ng-container>

        <!-- Progress Column -->
        <ng-container matColumnDef="progress">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold mat-subtitle-1 text-base">
            Progress
          </mat-header-cell>
          <mat-cell *matCellDef="let row" class="whitespace-nowrap"> {{ row.progress }}% </mat-cell>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold mat-subtitle-1 text-base">
            Name
          </mat-header-cell>
          <mat-cell *matCellDef="let row" class="whitespace-nowrap">
            <div class="flex items-center gap-3 py-4">
              <img src="/assets/images/profile/user-1.jpg" alt="profile" class="rounded-full" width="40" />
              <span class="text-base font-semibold">{{ row.name }}</span>
            </div>
          </mat-cell>
        </ng-container>

        <!-- Color Column -->
        <ng-container matColumnDef="color">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold mat-subtitle-1 text-base">
            Color
          </mat-header-cell>
          <mat-cell *matCellDef="let row" [style.color]="row.color" class="whitespace-nowrap">
            {{ row.color }}
          </mat-cell>
        </ng-container>

        <mat-header-row *matHeaderRowDef="displayedColumns"></mat-header-row>
        <mat-row *matRowDef="let row; columns: displayedColumns"> </mat-row>
      </mat-table>

      <mat-paginator [pageSizeOptions]="[5, 10, 25, 100]"></mat-paginator>
    </div>
`;var Mt=`  import { Component, ViewChild } from '@angular/core';
    import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
    import { MatSort } from '@angular/material/sort';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { BreakpointObserver } from '@angular/cdk/layout';
    import { MatCardModule } from '@angular/material/card';
    import { MatFormFieldModule } from '@angular/material/form-field';
    import { MatInputModule } from '@angular/material/input';


    /** Constants used to fill up our data base. */
    const COLORS = [
      'maroon',
      'red',
      'orange',
      'yellow',
      'olive',
      'green',
      'purple',
      'fuchsia',
      'lime',
      'teal',
      'aqua',
      'blue',
      'navy',
      'black',
      'gray',
    ];

    const NAMES = [
      'Maia',
      'Asher',
      'Olivia',
      'Atticus',
      'Amelia',
      'Jack',
      'Charlotte',
      'Theodore',
      'Isla',
      'Oliver',
      'Isabella',
      'Jasper',
      'Cora',
      'Levi',
      'Violet',
      'Arthur',
      'Mia',
      'Thomas',
      'Elizabeth',
    ];

    export interface UserData {
      id: string;
      name: string;
      progress: string;
      color: string;
    }

    /**
     * @title mix table */
     */
    @Component({
      selector: 'app-mix-table',
        imports: [MatTableModule, MatCardModule, MatPaginatorModule, MatFormFieldModule, MatInputModule],
      templateUrl: './mix-table.component.html'
    })
    export class AppMixTableComponent {

      displayedColumns = ['id', 'name', 'progress', 'color'];
        dataSource: MatTableDataSource<UserData>;
      
        @ViewChild(MatPaginator, { static: true }) paginator: MatPaginator =
          Object.create(null);
        @ViewChild(MatSort, { static: true }) sort: MatSort = Object.create(null);
      
        constructor(breakpointObserver: BreakpointObserver) {
          breakpointObserver.observe(['(max-width: 600px)']).subscribe((result) => {
            this.displayedColumns = result.matches
              ? ['id', 'name', 'progress', 'color']
              : ['id', 'name', 'progress', 'color'];
          });
      
          // Create 100 users
          const users: UserData[] = [];
          for (let i = 1; i <= 100; i++) {
            users.push(createNewUser(i));
          }
      
          // Assign the data to the data source for the table to render
          this.dataSource = new MatTableDataSource(users);
        }
      
        /**
         * Set the paginator and sort after the view init since this component will
         * be able to query its view for the initialized paginator and sort.
         */
        ngAfterViewInit(): void {
          this.dataSource.paginator = this.paginator;
          this.dataSource.sort = this.sort;
        }
      
        applyFilter(event: Event) {
          const filterValue = (event.target as HTMLInputElement).value;
          this.dataSource.filter = filterValue.trim().toLowerCase();
        }

    }

    /** Builds and returns a new User. */
    function createNewUser(id: number): UserData {
      const name =
        NAMES[Math.round(Math.random() * (NAMES.length - 1))] +
        ' ' +
        NAMES[Math.round(Math.random() * (NAMES.length - 1))].charAt(0) +
        '.';
      // tslint:disable-next-line - Disables all
      return {
        id: id.toString(),
        name: name,
        progress: Math.round(Math.random() * 100).toString(),
        color: COLORS[Math.round(Math.random() * (COLORS.length - 1))],
      };
    }
`;var Oa=()=>[5,10,25,100];function $a(e,o){e&1&&(ya$1(0,"mat-header-cell",24),FN(1," ID "),nf());}function Va(e,o){if(e&1&&(ya$1(0,"mat-cell",25),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.id," ");}}function Ja(e,o){e&1&&(ya$1(0,"mat-header-cell",26),FN(1," Progress "),nf());}function Wa(e,o){if(e&1&&(ya$1(0,"mat-cell",27),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.progress,"% ");}}function Ua(e,o){e&1&&(ya$1(0,"mat-header-cell",26),FN(1," Name "),nf());}function za(e,o){if(e&1&&(ya$1(0,"mat-cell",27)(1,"div",28),cD(2,"img",29),ya$1(3,"span",30),FN(4),nf()()()),e&2){let t=o.$implicit;sS(4),VD(t.name);}}function Ya(e,o){e&1&&(ya$1(0,"mat-header-cell",26),FN(1," Color "),nf());}function Ga(e,o){if(e&1&&(ya$1(0,"mat-cell",27),FN(1),nf()),e&2){let t=o.$implicit;_D("color",t.color),sS(),uf(" ",t.color," ");}}function Qa(e,o){e&1&&cD(0,"mat-header-row");}function qa(e,o){e&1&&cD(0,"mat-row");}var St=["maroon","red","orange","yellow","olive","green","purple","fuchsia","lime","teal","aqua","blue","navy","black","gray"],Se=["Maia","Asher","Olivia","Atticus","Amelia","Jack","Charlotte","Theodore","Isla","Oliver","Isabella","Jasper","Cora","Levi","Violet","Arthur","Mia","Thomas","Elizabeth"],Dt=(()=>{class e{constructor(t){this.codeForMixTable=yt,this.codeForMixTableTs=Mt,this.displayedColumns=["id","name","progress","color"],this.paginator=Object.create(null),this.sort=Object.create(null),t.observe(["(max-width: 600px)"]).subscribe(r=>{this.displayedColumns=r.matches?["id","name","progress","color"]:["id","name","progress","color"];});let s=[];for(let r=1;r<=100;r++)s.push(Ka(r));this.dataSource=new di$1(s);}ngAfterViewInit(){this.dataSource.paginator=this.paginator,this.dataSource.sort=this.sort;}applyFilter(t){let s=t.target.value;this.dataSource.filter=s.trim().toLowerCase();}static{this.\u0275fac=function(s){return new(s||e)(W(yi$1))};}static{this.\u0275cmp=$_({type:e,selectors:[["app-mix-table"]],viewQuery:function(s,r){if(s&1&&ED(Fi$1,7)(Qi$1,7),s&2){let _;cN(_=uN())&&(r.paginator=_.first),cN(_=uN())&&(r.sort=_.first);}},decls:37,vars:8,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],["appearance","outline",1,"w-full","hide-hint","mt-4"],["matInput","","placeholder","Filter",3,"keyup"],[1,"relative","overflow-auto","mt-8"],["matSort","",1,"min-w-full",3,"dataSource"],["matColumnDef","id"],["mat-sort-header","","class","font-semibold mat-subtitle-1 text-base ps-0!",4,"matHeaderCellDef"],["class","ps-0! whitespace-nowrap",4,"matCellDef"],["matColumnDef","progress"],["mat-sort-header","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["matColumnDef","color"],["class","whitespace-nowrap",3,"color",4,"matCellDef"],[4,"matHeaderRowDef"],[4,"matRowDef","matRowDefColumns"],[3,"pageSizeOptions"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-sort-header","",1,"font-semibold","mat-subtitle-1","text-base","ps-0!"],[1,"ps-0!","whitespace-nowrap"],["mat-sort-header","",1,"font-semibold","mat-subtitle-1","text-base"],[1,"whitespace-nowrap"],[1,"flex","items-center","gap-3","py-4"],["src","/assets/images/profile/user-1.jpg","alt","profile","width","40",1,"rounded-full"],[1,"text-base","font-semibold"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Data table with sorting, pagination, and filtering "),ya$1(3,"span",2),FN(4,"all functionality is in one table"),nf()(),ya$1(5,"div",3)(6,"mat-form-field",4)(7,"mat-label"),FN(8,"Search Here"),nf(),ya$1(9,"input",5),mD("keyup",function(Q){return r.applyFilter(Q)}),nf()(),ya$1(10,"div",6)(11,"mat-table",7),af(12,8),Yv(13,$a,2,0,"mat-header-cell",9)(14,Va,2,1,"mat-cell",10),$a$1(),af(15,11),Yv(16,Ja,2,0,"mat-header-cell",12)(17,Wa,2,1,"mat-cell",13),$a$1(),af(18,14),Yv(19,Ua,2,0,"mat-header-cell",12)(20,za,5,1,"mat-cell",13),$a$1(),af(21,15),Yv(22,Ya,2,0,"mat-header-cell",12)(23,Ga,2,3,"mat-cell",16),$a$1(),Yv(24,Qa,1,0,"mat-header-row",17)(25,qa,1,0,"mat-row",18),nf(),cD(26,"mat-paginator",19),nf()(),ya$1(27,"div",20)(28,"pre"),FN(29,"      "),cD(30,"code",21),FN(31,`
    `),nf()(),ya$1(32,"div",22)(33,"pre"),FN(34,"      "),cD(35,"code",23),FN(36,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(11),aD("dataSource",r.dataSource),sS(13),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("pageSizeOptions",KN(7,Oa)),sS(4),aD("highlight",r.codeForMixTable),sS(5),aD("highlightAuto",r.codeForMixTableTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,Ib,to$1,Fi$1,$t$1,Oa$1,tr,eg,Jp,oe,he,le,_],encapsulation:2});}}return e})();function Ka(e){let o=Se[Math.round(Math.random()*(Se.length-1))]+" "+Se[Math.round(Math.random()*(Se.length-1))].charAt(0)+".";return {id:e.toString(),name:o,progress:Math.round(Math.random()*100).toString(),color:St[Math.round(Math.random()*(St.length-1))]}}var vt=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="transactions" class="min-w-full">
        <!-- Item Column -->
        <ng-container matColumnDef="item">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base border-b-0">
            Item
          </th>
          <td mat-cell *matCellDef="let transaction" class="whitespace-nowrap">
            <div class="flex items-center gap-3 ">
              <img [src]="transaction.img" alt="product" width="45" class="rounded-md" />
              <span class="text-base font-semibold">{{ transaction.item }} </span>
            </div>
          </td>
          <td mat-footer-cell *matFooterCellDef class="font-semibold mat-subtitle-1 text-base whitespace-nowrap">
            Total
          </td>
        </ng-container>

        <!-- Cost Column -->
        <ng-container matColumnDef="cost">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
            Cost
          </th>
          <td mat-cell *matCellDef="let transaction" class="whitespace-nowrap">
            {{ transaction.cost | currency }}
          </td>
          <td mat-footer-cell *matFooterCellDef class="whitespace-nowrap">
            {{ getTotalCost() | currency }}
          </td>
        </ng-container>

        <!-- Item Description Column -->
        <ng-container matColumnDef="item-description">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name of the item purchased
          </th>
        </ng-container>

        <!-- Cost Description Column -->
        <ng-container matColumnDef="cost-description">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Cost of the item in USD
          </th>
        </ng-container>

        <!-- Disclaimer column -->
        <ng-container matColumnDef="disclaimer">
          <td mat-footer-cell *matFooterCellDef colspan="2" class="text-danger fw-medium whitespace-nowrap">
            Please note that the cost of items displayed are completely and
            totally made up.
          </td>
        </ng-container>

        <!-- The table will render two header rows, one data row per data object, and two footer rows. -->
        <tr mat-header-row *matHeaderRowDef="displayedColumns" class="example-first-header-row"></tr>
        <tr mat-header-row *matHeaderRowDef="['item-description', 'cost-description']"
          class="example-second-header-row italic"></tr>

        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>

        <tr mat-footer-row *matFooterRowDef="displayedColumns" class="example-first-footer-row font-bold"></tr>
        <tr mat-footer-row *matFooterRowDef="['disclaimer']" class="example-second-footer-row"></tr>
      </table>
    </div>
`;var Et=`  import { Component, OnInit } from '@angular/core';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatTableModule } from '@angular/material/table';
    import { MatDividerModule } from '@angular/material/divider';

    export interface Transaction {
      item: string;
      img: string;
      cost: number;
    }

    /**
     * @title multi-header-footer table */
     */
    @Component({
      selector: 'app-multi-header-footer-table',
        imports: [MatCardModule, MatTableModule, CommonModule, MatDividerModule],
        templateUrl: './multi-header-footer-table.component.html',
        styleUrls: ['./multi-header-footer-table.component.scss'],
    })
    export class AppMultiHeaderFooterTableComponent {

      displayedColumns: string[] = ['item', 'cost'];
        transactions: Transaction[] = [
          { img: '/assets/images/products/s1.jpg', item: 'Beach ball', cost: 4 },
          { img: '/assets/images/products/s2.jpg', item: 'Towel', cost: 5 },
          { img: '/assets/images/products/s3.jpg', item: 'Frisbee', cost: 2 },
          { img: '/assets/images/products/s4.jpg', item: 'Sunscreen', cost: 4 },
          { img: '/assets/images/products/s5.jpg', item: 'Cooler', cost: 25 },
          { img: '/assets/images/products/s6.jpg', item: 'Swim suit', cost: 15 },
        ];
      
        /** Gets the total cost of all transactions. */
        getTotalCost(): any {
          return this.transactions
            .map((t) => t.cost)
            .reduce((acc, value) => acc + value, 0);
        }

    }
`;var Xa=()=>["item-description","cost-description"],Za=()=>["disclaimer"];function eo(e,o){e&1&&(ya$1(0,"th",27),FN(1," Item "),nf());}function to(e,o){if(e&1&&(ya$1(0,"td",28)(1,"div",29),cD(2,"img",30),ya$1(3,"span",31),FN(4),nf()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.img,Iy),sS(2),uf("",t.item," ");}}function io(e,o){e&1&&(ya$1(0,"td",32),FN(1," Total "),nf());}function ao(e,o){e&1&&(ya$1(0,"th",33),FN(1," Cost "),nf());}function oo(e,o){if(e&1&&(ya$1(0,"td",28),FN(1),sA(2,"currency"),nf()),e&2){let t=o.$implicit;sS(),uf(" ",cA(2,1,t.cost)," ");}}function no(e,o){if(e&1&&(ya$1(0,"td",34),FN(1),sA(2,"currency"),nf()),e&2){let t=rN();sS(),uf(" ",cA(2,1,t.getTotalCost())," ");}}function lo(e,o){e&1&&(ya$1(0,"th",35),FN(1," Name of the item purchased "),nf());}function ro(e,o){e&1&&(ya$1(0,"th",35),FN(1," Cost of the item in USD "),nf());}function mo(e,o){e&1&&(ya$1(0,"td",36),FN(1," Please note that the cost of items displayed are completely and totally made up. "),nf());}function so(e,o){e&1&&cD(0,"tr",37);}function po(e,o){e&1&&cD(0,"tr",38);}function co(e,o){e&1&&cD(0,"tr",39);}function uo(e,o){e&1&&cD(0,"tr",40);}function ho(e,o){e&1&&cD(0,"tr",41);}var At=(()=>{class e{getTotalCost(){return this.transactions.map(t=>t.cost).reduce((t,s)=>t+s,0)}constructor(){this.codeForMultiHeaderFooterTable=vt,this.codeForMultiHeaderFooterTableTs=Et,this.displayedColumns=["item","cost"],this.transactions=[{img:"/assets/images/products/s1.jpg",item:"Beach ball",cost:4},{img:"/assets/images/products/s2.jpg",item:"Towel",cost:5},{img:"/assets/images/products/s3.jpg",item:"Frisbee",cost:2},{img:"/assets/images/products/s4.jpg",item:"Sunscreen",cost:4},{img:"/assets/images/products/s5.jpg",item:"Cooler",cost:25},{img:"/assets/images/products/s6.jpg",item:"Swim suit",cost:15}];}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-multi-header-footer-table"]],decls:37,vars:11,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","blo","ck"],["output",""],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","item"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base border-b-0",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["mat-footer-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matFooterCellDef"],["matColumnDef","cost"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["mat-footer-cell","","class","whitespace-nowrap",4,"matFooterCellDef"],["matColumnDef","item-description"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["matColumnDef","cost-description"],["matColumnDef","disclaimer"],["mat-footer-cell","","colspan","2","class","text-danger fw-medium whitespace-nowrap",4,"matFooterCellDef"],["mat-header-row","","class","example-first-header-row",4,"matHeaderRowDef"],["mat-header-row","","class","example-second-header-row italic",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["mat-footer-row","","class","example-first-footer-row font-bold!",4,"matFooterRowDef"],["mat-footer-row","","class","example-second-footer-row",4,"matFooterRowDef"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base","border-b-0"],["mat-cell","",1,"whitespace-nowrap"],[1,"flex","items-center","gap-3"],["alt","product","width","45",1,"rounded-md",3,"src"],[1,"text-base","font-semibold"],["mat-footer-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-footer-cell","",1,"whitespace-nowrap"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-footer-cell","","colspan","2",1,"text-danger","fw-medium","whitespace-nowrap"],["mat-header-row","",1,"example-first-header-row"],["mat-header-row","",1,"example-second-header-row","italic"],["mat-row",""],["mat-footer-row","",1,"example-first-footer-row","font-bold!"],["mat-footer-row","",1,"example-second-footer-row"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Table with multiple header and footer rows "),ya$1(3,"span",2),FN(4,"Pagination and search is avail"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),af(8,6),Yv(9,eo,2,0,"th",7)(10,to,5,2,"td",8)(11,io,2,0,"td",9),$a$1(),af(12,10),Yv(13,ao,2,0,"th",11)(14,oo,3,3,"td",8)(15,no,3,3,"td",12),$a$1(),af(16,13),Yv(17,lo,2,0,"th",14),$a$1(),af(18,15),Yv(19,ro,2,0,"th",14),$a$1(),af(20,16),Yv(21,mo,2,0,"td",17),$a$1(),Yv(22,so,1,0,"tr",18)(23,po,1,0,"tr",19)(24,co,1,0,"tr",20)(25,uo,1,0,"tr",21)(26,ho,1,0,"tr",22),nf()()(),ya$1(27,"div",23)(28,"pre"),FN(29,"      "),cD(30,"code",24),FN(31,`
    `),nf()(),ya$1(32,"div",25)(33,"pre"),FN(34,"      "),cD(35,"code",26),FN(36,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.transactions),sS(15),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matHeaderRowDef",KN(9,Xa)),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("matFooterRowDef",r.displayedColumns),sS(),aD("matFooterRowDef",KN(10,Za)),sS(4),aD("highlight",r.codeForMultiHeaderFooterTable),sS(5),aD("highlightAuto",r.codeForMultiHeaderFooterTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,cr,pr,mr,ur,hr,gr,vr,yr,MI,Jn$1,oe,he,le,_,bx],encapsulation:2});}}return e})();var Pt=`  <div class="relative overflow-auto">
      <mat-table #table [dataSource]="dataSource" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            Assigned
          </mat-header-cell>
          <mat-cell class="p-16 pl-0" *matCellDef="let element" class="whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-xs">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </mat-cell>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </mat-header-cell>
          <mat-cell class="p-4" *matCellDef="let element" class="whitespace-nowrap text-sm">
            {{ element.productName }}</mat-cell>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </mat-header-cell>
          <mat-cell class="p-4" *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </mat-cell>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm text-right rtl:text-left pr-0">
            Budget
          </mat-header-cell>
          <mat-cell class="p-16 text-sm pr-0 text-right rtl:text-left whitespace-nowrap" *matCellDef="let element">
            {{ element.budget }}k</mat-cell>
        </ng-container>

        <mat-header-row *matHeaderRowDef="displayedColumns"></mat-header-row>
        <mat-row *matRowDef="let row; columns: displayedColumns"></mat-row>
      </mat-table>

      <mat-paginator #paginator [pageSize]="10" [pageSizeOptions]="[5, 10, 20]">
      </mat-paginator>
    </div>
`;var Ht=`  import { Component, ViewChild } from '@angular/core';
    import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { BreakpointObserver } from '@angular/cdk/layout';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatDividerModule } from '@angular/material/divider';


    export interface Element {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const PRODUCT_DATA: Element[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
    ];

    /**
     * @title pagination table */
     */
    @Component({
      selector: 'app-pagination-table',
      imports: [
        MatCardModule,
        MatTableModule,
        CommonModule,
        MatPaginatorModule,
        MatDividerModule,
        Highlight,
        HighlightAuto,
        HighlightLineNumbers,
        AppCodeViewComponent,
      ],
      templateUrl: './pagination-table.component.html',
    })
    export class AppPaginationTableComponent {

      displayedColumns = ['assigned', 'name', 'priority', 'budget'];
        dataSource = new MatTableDataSource<Element>(PRODUCT_DATA);
      
        constructor(breakpointObserver: BreakpointObserver) {
          breakpointObserver.observe(['(max-width: 600px)']).subscribe((result) => {
            this.displayedColumns = result.matches
              ? ['assigned', 'name', 'priority', 'budget']
              : ['assigned', 'name', 'priority', 'budget'];
          });
        }
      
        @ViewChild(MatPaginator, { static: true }) paginator: MatPaginator =
          Object.create(null);
      
        /**
         * Set the paginator after the view init since this component will
         * be able to query its view for the initialized paginator.
         */
        ngAfterViewInit(): void {
          this.dataSource.paginator = this.paginator;
        }
    }
`;var go=()=>[5,10,20];function fo(e,o){e&1&&(ya$1(0,"mat-header-cell",24),FN(1," Assigned "),nf());}function bo(e,o){if(e&1&&(ya$1(0,"mat-cell",25)(1,"div",26),cD(2,"img",27),ya$1(3,"div",28)(4,"h6",29),FN(5),nf(),ya$1(6,"span",30),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function Co(e,o){e&1&&(ya$1(0,"mat-header-cell",31),FN(1," Name "),nf());}function xo(e,o){if(e&1&&(ya$1(0,"mat-cell",32),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName);}}function _o(e,o){e&1&&(ya$1(0,"mat-header-cell",31),FN(1," Priority "),nf());}function To(e,o){if(e&1&&(ya$1(0,"span",33),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function wo(e,o){if(e&1&&(ya$1(0,"span",34),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function yo(e,o){if(e&1&&(ya$1(0,"span",35),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Mo(e,o){if(e&1&&(ya$1(0,"span",36),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function So(e,o){if(e&1&&(ya$1(0,"span",33),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Do(e,o){if(e&1&&(ya$1(0,"mat-cell",25),jM(1,To,3,3,"span",33),jM(2,wo,3,3,"span",34),jM(3,yo,3,3,"span",35),jM(4,Mo,3,3,"span",36),jM(5,So,3,3,"span",33),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function vo(e,o){e&1&&(ya$1(0,"mat-header-cell",37),FN(1," Budget "),nf());}function Eo(e,o){if(e&1&&(ya$1(0,"mat-cell",25),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k");}}function Ao(e,o){e&1&&cD(0,"mat-header-row");}function Po(e,o){e&1&&cD(0,"mat-row");}var Ho=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"}],Rt=(()=>{class e{constructor(t){this.codeForPaginationTable=Pt,this.codeForPaginationTableTs=Ht,this.displayedColumns=["assigned","name","priority","budget"],this.dataSource=new di$1(Ho),this.paginator=Object.create(null),t.observe(["(max-width: 600px)"]).subscribe(s=>{this.displayedColumns=s.matches?["assigned","name","priority","budget"]:["assigned","name","priority","budget"];});}ngAfterViewInit(){this.dataSource.paginator=this.paginator;}static{this.\u0275fac=function(s){return new(s||e)(W(yi$1))};}static{this.\u0275cmp=$_({type:e,selectors:[["app-pagination-table"]],viewQuery:function(s,r){if(s&1&&ED(Fi$1,7),s&2){let _;cN(_=uN())&&(r.paginator=_.first);}},decls:35,vars:9,consts:[["table",""],["paginator",""],[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],[1,"min-w-full",3,"dataSource"],["matColumnDef","assigned"],["class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["class","whitespace-nowrap text-sm",4,"matCellDef"],["matColumnDef","priority"],["matColumnDef","budget"],["class","font-semibold mat-subtitle-1 text-sm text-right rtl:text-left pe-0",4,"matHeaderCellDef"],[4,"matHeaderRowDef"],[4,"matRowDef","matRowDefColumns"],[3,"pageSize","pageSizeOptions"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],[1,"whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-sm","font-semibold"],[1,"text-xs"],[1,"font-semibold","mat-subtitle-1","text-sm"],[1,"whitespace-nowrap","text-sm"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"font-semibold","mat-subtitle-1","text-sm","text-right","rtl:text-left","pe-0"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",2)(1,"h4",3),FN(2," Pagination Table "),ya$1(3,"span",4),FN(4,"get nore item with pagination"),nf()(),ya$1(5,"div",5)(6,"div",6)(7,"mat-table",7,0),af(9,8),Yv(10,fo,2,0,"mat-header-cell",9)(11,bo,8,3,"mat-cell",10),$a$1(),af(12,11),Yv(13,Co,2,0,"mat-header-cell",12)(14,xo,2,1,"mat-cell",13),$a$1(),af(15,14),Yv(16,_o,2,0,"mat-header-cell",12)(17,Do,6,5,"mat-cell",10),$a$1(),af(18,15),Yv(19,vo,2,0,"mat-header-cell",16)(20,Eo,2,1,"mat-cell",10),$a$1(),Yv(21,Ao,1,0,"mat-header-row",17)(22,Po,1,0,"mat-row",18),nf(),cD(23,"mat-paginator",19,1),nf()(),ya$1(25,"div",20)(26,"pre"),FN(27,"      "),cD(28,"code",21),FN(29,`
    `),nf()(),ya$1(30,"div",22)(31,"pre"),FN(32,"      "),cD(33,"code",23),FN(34,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(14),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("pageSize",10)("pageSizeOptions",KN(8,go)),sS(5),aD("highlight",r.codeForPaginationTable),sS(5),aD("highlightAuto",r.codeForPaginationTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,MI,to$1,Fi$1,Jn$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var Nt=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="data" class="min-w-full">
        <!-- Index Column -->
        <ng-container matColumnDef="$implicit">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            $implicit
          </th>
          <td mat-cell *matCellDef="let data" class="pl-0 whitespace-nowrap">{{ data }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="index">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            index
          </th>
          <td mat-cell *matCellDef="let index = index" class="whitespace-nowrap">{{ index }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="count">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            count
          </th>
          <td mat-cell *matCellDef="let count = count" class="whitespace-nowrap">{{ count }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="first">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            first
          </th>
          <td mat-cell *matCellDef="let first = first" class="whitespace-nowrap">{{ first }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="last">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            last
          </th>
          <td mat-cell *matCellDef="let last = last" class="whitespace-nowrap">{{ last }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="even">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            even
          </th>
          <td mat-cell *matCellDef="let even = even" class="whitespace-nowrap">{{ even }}</td>
        </ng-container>

        <!-- Index Column -->
        <ng-container matColumnDef="odd">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            odd
          </th>
          <td mat-cell *matCellDef="let odd = odd" class="whitespace-nowrap">{{ odd }}</td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>
      </table>
    </div>
`;var It=`  import { Component, OnInit } from '@angular/core';
    import { MatCardModule } from '@angular/material/card';
    import { MatDividerModule } from '@angular/material/divider';
    import { MatTableModule } from '@angular/material/table';


    /**
     * @title Row Context table */
     */
    @Component({
      selector: 'app-row-context-table',
      imports: [MatCardModule, MatTableModule, MatDividerModule],
      templateUrl: './row-context-table.component.html',
    })
    export class AppRowContextTableComponent {

      displayedColumns: string[] = [
        '$implicit',
        'index',
        'count',
        'first',
        'last',
        'even',
        'odd',
      ];
      data: string[] = ['one', 'two', 'three', 'four', 'five'];
    }
`;function Ro(e,o){e&1&&(ya$1(0,"th",23),FN(1," $implicit "),nf());}function No(e,o){if(e&1&&(ya$1(0,"td",24),FN(1),nf()),e&2){let t=o.$implicit;sS(),VD(t);}}function Io(e,o){e&1&&(ya$1(0,"th",25),FN(1," index "),nf());}function Fo(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.index;sS(),VD(t);}}function jo(e,o){e&1&&(ya$1(0,"th",25),FN(1," count "),nf());}function Lo(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.count;sS(),VD(t);}}function Bo(e,o){e&1&&(ya$1(0,"th",25),FN(1," first "),nf());}function ko(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.first;sS(),VD(t);}}function Oo(e,o){e&1&&(ya$1(0,"th",25),FN(1," last "),nf());}function $o(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.last;sS(),VD(t);}}function Vo(e,o){e&1&&(ya$1(0,"th",25),FN(1," even "),nf());}function Jo(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.even;sS(),VD(t);}}function Wo(e,o){e&1&&(ya$1(0,"th",25),FN(1," odd "),nf());}function Uo(e,o){if(e&1&&(ya$1(0,"td",26),FN(1),nf()),e&2){let t=o.odd;sS(),VD(t);}}function zo(e,o){e&1&&cD(0,"tr",27);}function Yo(e,o){e&1&&cD(0,"tr",28);}var Ft=(()=>{class e{constructor(){this.codeForRowContextTable=Nt,this.codeForRowContextTableTs=It,this.displayedColumns=["$implicit","index","count","first","last","even","odd"],this.data=["one","two","three","four","five"];}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-row-context-table"]],decls:41,vars:6,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","$implicit"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","index"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","count"],["matColumnDef","first"],["matColumnDef","last"],["matColumnDef","even"],["matColumnDef","odd"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-cell","",1,"whitespace-nowrap"],["mat-header-row",""],["mat-row",""]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Row context table "),ya$1(3,"span",2),FN(4,"Sell new products"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),af(8,6),Yv(9,Ro,2,0,"th",7)(10,No,2,1,"td",8),$a$1(),af(11,9),Yv(12,Io,2,0,"th",10)(13,Fo,2,1,"td",11),$a$1(),af(14,12),Yv(15,jo,2,0,"th",10)(16,Lo,2,1,"td",11),$a$1(),af(17,13),Yv(18,Bo,2,0,"th",10)(19,ko,2,1,"td",11),$a$1(),af(20,14),Yv(21,Oo,2,0,"th",10)(22,$o,2,1,"td",11),$a$1(),af(23,15),Yv(24,Vo,2,0,"th",10)(25,Jo,2,1,"td",11),$a$1(),af(26,16),Yv(27,Wo,2,0,"th",10)(28,Uo,2,1,"td",11),$a$1(),Yv(29,zo,1,0,"tr",17)(30,Yo,1,0,"tr",18),nf()()(),ya$1(31,"div",19)(32,"pre"),FN(33,"      "),cD(34,"code",20),FN(35,`
    `),nf()(),ya$1(36,"div",21)(37,"pre"),FN(38,"      "),cD(39,"code",22),FN(40,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.data),sS(22),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(4),aD("highlight",r.codeForRowContextTable),sS(5),aD("highlightAuto",r.codeForRowContextTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,Jn$1,oe,he,le,_],encapsulation:2});}}return e})();var jt=`  <div class="relative overflow-auto">
      <table mat-table [dataSource]="dataSource" class="min-w-full">
        <!-- Checkbox Column -->
        <ng-container matColumnDef="select">
          <th mat-header-cell *matHeaderCellDef class="pl-0">
            <mat-checkbox (change)="$event ? masterToggle() : null" [checked]="selection.hasValue() && isAllSelected()"
              color="primary" [indeterminate]="selection.hasValue() && !isAllSelected()" [aria-label]="checkboxLabel()">
            </mat-checkbox>
          </th>
          <td mat-cell *matCellDef="let row" class="pl-0 whitespace-nowrap">
            <mat-checkbox (click)="$event.stopPropagation()" (change)="$event ? selection.toggle(row) : null"
              color="primary" [checked]="selection.isSelected(row)" [aria-label]="checkboxLabel(row)">
            </mat-checkbox>
          </td>
        </ng-container>

        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Assigned
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-xs">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap text-sm">
            {{ element.productName }}
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Budget
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap text-sm">
            {{ element.budget }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns" (click)="selection.toggle(row)"></tr>
      </table>
    </div>
`;var Lt=`  import { Component, OnInit } from '@angular/core';
    import { SelectionModel } from '@angular/cdk/collections';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatCheckboxModule } from '@angular/material/checkbox';
    import { MatDividerModule } from '@angular/material/divider';

    export interface PeriodicElement {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const ELEMENT_DATA: PeriodicElement[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
    ];

    /**
     * @title selection table */
     */
    @Component({
      selector: 'app-selection-table',
        imports: [
          MatCardModule,
          MatTableModule,
          CommonModule,
          MatCheckboxModule,
          MatDividerModule
        ],
        templateUrl: './selection-table.component.html',
    })
    export class AppSelectionTableComponent {

      displayedColumns: string[] = [
          'select',
          'assigned',
          'name',
          'priority',
          'budget',
        ];
        dataSource = new MatTableDataSource<PeriodicElement>(ELEMENT_DATA);
        selection = new SelectionModel<PeriodicElement>(true, []);
      
        /** Whether the number of selected elements matches the total number of rows. */
        isAllSelected(): any {
          const numSelected = this.selection.selected.length;
          const numRows = this.dataSource.data.length;
          return numSelected === numRows;
        }
      
        /** Selects all rows if they are not all selected; otherwise clear selection. */
        masterToggle(): void {
          this.isAllSelected()
            ? this.selection.clear()
            : this.dataSource.data.forEach((row) => this.selection.select(row));
        }
      
        /** The label for the checkbox on the passed row */
        checkboxLabel(row?: PeriodicElement): string {
          if (!row) {
            return {this.isAllSelected() ? 'select' : 'deselect'} all;
          }
          return {this.selection.isSelected(row) ? 'deselect' : 'select'} row {
            row.position + 1
          };
        }

    }
`;function Go(e,o){if(e&1){let t=QM();ya$1(0,"th",22)(1,"mat-checkbox",23),mD("change",function(r){kh(t);let _=rN();return Ph(r?_.masterToggle():null)}),nf()();}if(e&2){let t=rN();sS(),aD("checked",t.selection.hasValue()&&t.isAllSelected())("indeterminate",t.selection.hasValue()&&!t.isAllSelected()),iD("aria-label",t.checkboxLabel());}}function Qo(e,o){if(e&1){let t=QM();ya$1(0,"td",24)(1,"mat-checkbox",25),mD("click",function(r){return r.stopPropagation()})("change",function(r){let _=kh(t).$implicit,Q=rN();return Ph(r?Q.selection.toggle(_):null)}),nf()();}if(e&2){let t=o.$implicit,s=rN();sS(),aD("checked",s.selection.isSelected(t)),iD("aria-label",s.checkboxLabel(t));}}function qo(e,o){e&1&&(ya$1(0,"th",26),FN(1," Assigned "),nf());}function Ko(e,o){if(e&1&&(ya$1(0,"td",27)(1,"div",28),cD(2,"img",29),ya$1(3,"div",30)(4,"h6",31),FN(5),nf(),ya$1(6,"span",32),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function Xo(e,o){e&1&&(ya$1(0,"th",26),FN(1," Name "),nf());}function Zo(e,o){if(e&1&&(ya$1(0,"td",33),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName," ");}}function en(e,o){e&1&&(ya$1(0,"th",26),FN(1," Priority "),nf());}function tn(e,o){if(e&1&&(ya$1(0,"span",34),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function an(e,o){if(e&1&&(ya$1(0,"span",35),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function on(e,o){if(e&1&&(ya$1(0,"span",36),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function nn(e,o){if(e&1&&(ya$1(0,"span",37),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function ln(e,o){if(e&1&&(ya$1(0,"span",38),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function rn(e,o){if(e&1&&(ya$1(0,"td",27),jM(1,tn,3,3,"span",34),jM(2,an,3,3,"span",35),jM(3,on,3,3,"span",36),jM(4,nn,3,3,"span",37),jM(5,ln,3,3,"span",38),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function mn(e,o){e&1&&(ya$1(0,"th",26),FN(1," Budget "),nf());}function sn(e,o){if(e&1&&(ya$1(0,"td",33),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function pn(e,o){e&1&&cD(0,"tr",39);}function dn(e,o){if(e&1){let t=QM();ya$1(0,"tr",40),mD("click",function(){let r=kh(t).$implicit,_=rN();return Ph(_.selection.toggle(r))}),nf();}}var cn=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"}],Bt=(()=>{class e{isAllSelected(){let t=this.selection.selected.length,s=this.dataSource.data.length;return t===s}masterToggle(){this.isAllSelected()?this.selection.clear():this.dataSource.data.forEach(t=>this.selection.select(t));}checkboxLabel(t){return t?`${this.selection.isSelected(t)?"deselect":"select"} row ${t.position+1}`:`${this.isAllSelected()?"select":"deselect"} all`}constructor(){this.codeForSelectionTable=jt,this.codeForSelectionTableTs=Lt,this.displayedColumns=["select","assigned","name","priority","budget"],this.dataSource=new di$1(cn),this.selection=new Kt$1(true,[]);}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-selection-table"]],decls:35,vars:6,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","select"],["mat-header-cell","","class","ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","assigned"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["mat-cell","","class","text-sm whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["matColumnDef","budget"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",3,"click",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"ps-0"],["color","primary",3,"change","checked","indeterminate","aria-label"],["mat-cell","",1,"ps-0","whitespace-nowrap"],["color","primary",3,"click","change","checked","aria-label"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-cell","",1,"whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-sm","font-semibold"],[1,"text-xs"],["mat-cell","",1,"text-sm","whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"],["mat-header-row",""],["mat-row","",3,"click"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Selection Table "),ya$1(3,"span",2),FN(4,"single one or more then one item"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),af(8,6),Yv(9,Go,2,3,"th",7)(10,Qo,2,2,"td",8),$a$1(),af(11,9),Yv(12,qo,2,0,"th",10)(13,Ko,8,3,"td",11),$a$1(),af(14,12),Yv(15,Xo,2,0,"th",10)(16,Zo,2,1,"td",13),$a$1(),af(17,14),Yv(18,en,2,0,"th",10)(19,rn,6,5,"td",11),$a$1(),af(20,15),Yv(21,mn,2,0,"th",10)(22,sn,2,1,"td",13),$a$1(),Yv(23,pn,1,0,"tr",16)(24,dn,1,0,"tr",17),nf()()(),ya$1(25,"div",18)(26,"pre"),FN(27,"      "),cD(28,"code",19),FN(29,`
    `),nf()(),ya$1(30,"div",20)(31,"pre"),FN(32,"      "),cD(33,"code",21),FN(34,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(16),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(4),aD("highlight",r.codeForSelectionTable),sS(5),aD("highlightAuto",r.codeForSelectionTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,MI,Gn$1,nn$1,Jn$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var kt=`  <div class="relative overflow-auto">
      <mat-table class="min-w-full" #table [dataSource]="dataSource" matSort (matSortChange)="announceSortChange($event)"
        class="mat-elevation-z8" style="max-height: 500px; overflow: auto">
        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <mat-header-cell *matHeaderCellDef mat-sort-header="uname" class="font-semibold  text-sm pl-0">
            Assigned
          </mat-header-cell>
          <mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class=" text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-xs">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </mat-cell>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold  text-sm">
            Name
          </mat-header-cell>
          <mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.name }}
          </mat-cell>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold  text-sm">
            Priority
          </mat-header-cell>
          <mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </mat-cell>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <mat-header-cell *matHeaderCellDef mat-sort-header class="font-semibold  text-sm">
            Budget
          </mat-header-cell>
          <mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.budget }}k
          </mat-cell>
        </ng-container>

        <mat-header-row *matHeaderRowDef="displayedColumns"></mat-header-row>
        <mat-row *matRowDef="let row; columns: displayedColumns"></mat-row>
      </mat-table>
    </div>
`;var Ot=`  import { LiveAnnouncer } from '@angular/cdk/a11y';
    import { Component, inject, OnInit, ViewChild } from '@angular/core';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { MatSort, MatSortModule, Sort } from '@angular/material/sort';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatDividerModule } from '@angular/material/divider';

    export interface Element {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      name: string;
      budget: number;
      priority: string;
    }

    const ELEMENT_DATA: Element[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        name: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        name: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        name: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        name: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 5,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        name: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 6,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        name: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
    ];

    /**
     * @title selection table */
     */
    @Component({
      selector: 'app-sortable-table',
        imports: [MatCardModule, MatTableModule, CommonModule, MatDividerModule, MatSortModule],
        templateUrl: './sortable-table.component.html',
    })
    export class AppSortableTableComponent {

      private _liveAnnouncer = inject(LiveAnnouncer);

      displayedColumns = ['assigned', 'name', 'priority', 'budget'];
      dataSource = new MatTableDataSource(ELEMENT_DATA);
    
      @ViewChild(MatSort, { static: true }) sort: MatSort = Object.create(null);
    
      /**
       * Set the sort after the view init since this component will
       * be able to query its view for the initialized sort.
       */
      ngAfterViewInit(): void {
        this.dataSource.sort = this.sort;
      }  

      announceSortChange(sortState: Sort) {
          // This example uses English messages. If your application supports
          // multiple language, you would internationalize these strings.
          // Furthermore, you can customize the message to add additional
          // details about the values being sorted.
          if (sortState.direction) {
            this._liveAnnouncer.announce('Sorted {sortState.direction}ending');
          } else {
            this._liveAnnouncer.announce('Sorting cleared');
          }
        }
      
        ngOnInit(): void {}

    }
`;function un(e,o){e&1&&(ya$1(0,"mat-header-cell",22),FN(1," Assigned "),nf());}function hn(e,o){if(e&1&&(ya$1(0,"mat-cell",23)(1,"div",24),cD(2,"img",25),ya$1(3,"div",26)(4,"h6",27),FN(5),nf(),ya$1(6,"span",28),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function gn(e,o){e&1&&(ya$1(0,"mat-header-cell",29),FN(1," Name "),nf());}function fn(e,o){if(e&1&&(ya$1(0,"mat-cell",30),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.name," ");}}function bn(e,o){e&1&&(ya$1(0,"mat-header-cell",29),FN(1," Priority "),nf());}function Cn(e,o){if(e&1&&(ya$1(0,"span",32),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function xn(e,o){if(e&1&&(ya$1(0,"span",33),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function _n(e,o){if(e&1&&(ya$1(0,"span",34),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Tn(e,o){if(e&1&&(ya$1(0,"span",35),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function wn(e,o){if(e&1&&(ya$1(0,"span",36),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function yn(e,o){if(e&1&&(ya$1(0,"mat-cell",31),jM(1,Cn,3,3,"span",32),jM(2,xn,3,3,"span",33),jM(3,_n,3,3,"span",34),jM(4,Tn,3,3,"span",35),jM(5,wn,3,3,"span",36),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function Mn(e,o){e&1&&(ya$1(0,"mat-header-cell",29),FN(1," Budget "),nf());}function Sn(e,o){if(e&1&&(ya$1(0,"mat-cell",30),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function Dn(e,o){e&1&&cD(0,"mat-header-row");}function vn(e,o){e&1&&cD(0,"mat-row");}var En=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",name:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",name:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",name:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",name:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:5,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",name:"Elite Admin",budget:3.9,priority:"low"},{id:6,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",name:"Real Homes Theme",budget:24.5,priority:"medium"}],$t=(()=>{class e{constructor(){this.codeForSortableTable=kt,this.codeForSortableTableTs=Ot,this._liveAnnouncer=g(Di$1),this.displayedColumns=["assigned","name","priority","budget"],this.dataSource=new di$1(En),this.sort=Object.create(null);}ngAfterViewInit(){this.dataSource.sort=this.sort;}announceSortChange(t){t.direction?this._liveAnnouncer.announce(`Sorted ${t.direction}ending`):this._liveAnnouncer.announce("Sorting cleared");}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-sortable-table"]],viewQuery:function(s,r){if(s&1&&ED(Qi$1,7),s&2){let _;cN(_=uN())&&(r.sort=_.first);}},decls:33,vars:6,consts:[["table",""],[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","overflow-auto"],["matSort","",1,"mat-elevation-z8",2,"max-height","500px","overflow","auto",3,"matSortChange","dataSource"],["matColumnDef","assigned"],["mat-sort-header","uname","class","font-semibold  text-sm ps-0",4,"matHeaderCellDef"],["class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["mat-sort-header","","class","font-semibold  text-sm",4,"matHeaderCellDef"],["class","text-sm whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","budget"],[4,"matHeaderRowDef"],[4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-sort-header","uname",1,"font-semibold","text-sm","ps-0"],[1,"ps-0","whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"text-sm","font-semibold"],[1,"text-xs"],["mat-sort-header","",1,"font-semibold","text-sm"],[1,"text-sm","whitespace-nowrap"],[1,"whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",1)(1,"h4",2),FN(2," Sortable Table "),ya$1(3,"span",3),FN(4,"sort your item"),nf()(),ya$1(5,"div",4)(6,"div",5)(7,"mat-table",6,0),mD("matSortChange",function(Q){return r.announceSortChange(Q)}),af(9,7),Yv(10,un,2,0,"mat-header-cell",8)(11,hn,8,3,"mat-cell",9),$a$1(),af(12,10),Yv(13,gn,2,0,"mat-header-cell",11)(14,fn,2,1,"mat-cell",12),$a$1(),af(15,13),Yv(16,bn,2,0,"mat-header-cell",11)(17,yn,6,5,"mat-cell",14),$a$1(),af(18,15),Yv(19,Mn,2,0,"mat-header-cell",11)(20,Sn,2,1,"mat-cell",12),$a$1(),Yv(21,Dn,1,0,"mat-header-row",16)(22,vn,1,0,"mat-row",17),nf()()(),ya$1(23,"div",18)(24,"pre"),FN(25,"      "),cD(26,"code",19),FN(27,`
    `),nf()(),ya$1(28,"div",20)(29,"pre"),FN(30,"      "),cD(31,"code",21),FN(32,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(14),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(4),aD("highlight",r.codeForSortableTable),sS(5),aD("highlightAuto",r.codeForSortableTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,MI,Jn$1,Wo$1,Qi$1,Uo$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var Vt=`  <div class="relative example-container h-[400px] w-[550px] overflow-auto">
      <table mat-table [dataSource]="dataSource">
        <!-- Name Column -->
        <ng-container matColumnDef="assigned" sticky>
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            Assigned
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-xs">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Position Column -->
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.productName }}
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget" class="font-semibold mat-subtitle-1 text-sm">
          <th mat-header-cell *matHeaderCellDef>Budget</th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.budget }}k
          </td>
        </ng-container>

        <!-- Star Column -->
        <ng-container matColumnDef="star" stickyEnd>
          <th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            <mat-icon>more_vert</mat-icon>
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>
      </table>
    </div>
`;var Jt=`  import { Component, OnInit } from '@angular/core';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatTableModule } from '@angular/material/table';
    import { MatIconModule } from '@angular/material/icon';
    import { MatDividerModule } from '@angular/material/divider';

    export interface PeriodicElement {
      id: number; 
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const ELEMENT_DATA: PeriodicElement[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 5,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 6,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 7,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 8,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
    ];

    /**
     * @title sticky column table */
     */
    @Component({
      selector: 'app-sticky-column-table',
        imports: [
          MatCardModule,
          MatTableModule,
          MatIconModule,
          CommonModule,
          MatDividerModule
        ],
        templateUrl: './sticky-column-table.component.html',
        styleUrls: ['./sticky-column-table.component.scss'],
    })
    export class AppStickyColumnTableComponent {

      displayedColumns = [
        'assigned',
        'name',
        'priority',
        'budget',
        'priority',
        'name',
        'budget',
        'name',
      ];
      dataSource = ELEMENT_DATA;

    }
`;function An(e,o){e&1&&(ya$1(0,"th",23),FN(1," Assigned "),nf());}function Pn(e,o){if(e&1&&(ya$1(0,"td",24)(1,"div",25),cD(2,"img",26),ya$1(3,"div",27)(4,"h6",28),FN(5),nf(),ya$1(6,"span",29),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function Hn(e,o){e&1&&(ya$1(0,"th",30),FN(1," Name "),nf());}function Rn(e,o){if(e&1&&(ya$1(0,"td",31),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName," ");}}function Nn(e,o){e&1&&(ya$1(0,"th",30),FN(1," Priority "),nf());}function In(e,o){if(e&1&&(ya$1(0,"span",33),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Fn(e,o){if(e&1&&(ya$1(0,"span",34),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function jn(e,o){if(e&1&&(ya$1(0,"span",35),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Ln(e,o){if(e&1&&(ya$1(0,"span",36),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Bn(e,o){if(e&1&&(ya$1(0,"span",37),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function kn(e,o){if(e&1&&(ya$1(0,"td",32),jM(1,In,3,3,"span",33),jM(2,Fn,3,3,"span",34),jM(3,jn,3,3,"span",35),jM(4,Ln,3,3,"span",36),jM(5,Bn,3,3,"span",37),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function On(e,o){e&1&&(ya$1(0,"th",38),FN(1,"Budget"),nf());}function $n(e,o){if(e&1&&(ya$1(0,"td",31),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function Vn(e,o){e&1&&cD(0,"th",38);}function Jn(e,o){e&1&&(ya$1(0,"td",32)(1,"mat-icon"),FN(2,"more_vert"),nf()());}function Wn(e,o){e&1&&cD(0,"tr",39);}function Un(e,o){e&1&&cD(0,"tr",40);}var zn=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:5,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:6,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:7,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:8,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"}],Wt=(()=>{class e{constructor(){this.codeForStickyColumnTable=Vt,this.codeForStickyColumnTableTs=Jt,this.displayedColumns=["assigned","name","priority","budget","priority","name","budget","name"],this.dataSource=zn;}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-sticky-column-table"]],decls:35,vars:6,consts:[[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","example-container","h-[400px]","w-[550px]","overflow-auto"],["mat-table","",3,"dataSource"],["matColumnDef","assigned","sticky",""],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["mat-cell","","class","text-sm whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","budget",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-header-cell","",4,"matHeaderCellDef"],["matColumnDef","star","stickyEnd",""],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-sm","font-semibold"],[1,"text-xs"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-cell","",1,"text-sm","whitespace-nowrap"],["mat-cell","",1,"whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"],["mat-header-cell",""],["mat-header-row",""],["mat-row",""]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",0)(1,"h4",1),FN(2," Sticky Column table "),ya$1(3,"span",2),FN(4,"sticky column with table"),nf()(),ya$1(5,"div",3)(6,"div",4)(7,"table",5),af(8,6),Yv(9,An,2,0,"th",7)(10,Pn,8,3,"td",8),$a$1(),af(11,9),Yv(12,Hn,2,0,"th",10)(13,Rn,2,1,"td",11),$a$1(),af(14,12),Yv(15,Nn,2,0,"th",10)(16,kn,6,5,"td",13),$a$1(),af(17,14),Yv(18,On,2,0,"th",15)(19,$n,2,1,"td",11),$a$1(),af(20,16),Yv(21,Vn,1,0,"th",15)(22,Jn,3,0,"td",13),$a$1(),Yv(23,Wn,1,0,"tr",17)(24,Un,1,0,"tr",18),nf()()(),ya$1(25,"div",19)(26,"pre"),FN(27,"      "),cD(28,"code",20),FN(29,`
    `),nf()(),ya$1(30,"div",21)(31,"pre"),FN(32,"      "),cD(33,"code",22),FN(34,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(16),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(4),aD("highlight",r.codeForStickyColumnTable),sS(5),aD("highlightAuto",r.codeForStickyColumnTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,ya$2,ka,MI,Jn$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var Ut=`  <div class="relative example-container h-[270px] overflow-auto">
      <table mat-table [dataSource]="transactions" class="min-w-full">
        <!-- Item Column -->
        <ng-container matColumnDef="item">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base pl-0">
            Item
          </th>
          <td mat-cell *matCellDef="let transaction" class="pl-0 whitespace-nowrap">
            <div class="flex items-center gap-3 ">
              <img [src]="transaction.img" alt="product" width="45" class="rounded-md" />
              <span class="text-base font-semibold">{{ transaction.item }} </span>
            </div>
          </td>
          <td mat-footer-cell *matFooterCellDef class="pl-0 font-semibold whitespace-nowrap">Total</td> 
        </ng-container>

        <!-- Cost Column -->
        <ng-container matColumnDef="cost">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-base">
            Cost
          </th>
          <td mat-cell *matCellDef="let transaction" class="whitespace-nowrap">
            {{ transaction.cost | currency }}
          </td>
          <td mat-footer-cell *matFooterCellDef class="whitespace-nowrap">
            {{ getTotalCost() | currency }}
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>
        <tr class="font-bold" mat-footer-row *matFooterRowDef="displayedColumns; sticky: true"></tr>
      </table>
    </div>
`,zt=`  <div class="relative example-container h-[270px] overflow-auto">
      <table mat-table [dataSource]="dataSource" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            Assigned
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-xs">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.productName }}
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            } @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Budget
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.budget }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns1; sticky: true"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns1"></tr>
      </table>
    </div>
`;var Yt=`  import { Component, OnInit } from '@angular/core';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatTableModule } from '@angular/material/table';
    import { MatDividerModule } from '@angular/material/divider';

    export interface Transaction {
      item: string;
      img: string;
      cost: number;
    }

    /**
     * @title sticky Footer table */
     */
    @Component({
      selector: 'app-sticky-header-footer-table',
        imports: [MatCardModule, MatTableModule, CommonModule, MatDividerModule],
        templateUrl: './sticky-header-footer-table.component.html',
        styleUrls: ['./sticky-header-footer-table.component.scss'],
    })
    export class AppStickyHeaderFooterTableComponent {

      displayedColumns = ['item', 'cost'];
        transactions: Transaction[] = [
          { img: '/assets/images/products/s1.jpg', item: 'Beach ball', cost: 4 },
          { img: '/assets/images/products/s2.jpg', item: 'Towel', cost: 5 },
          { img: '/assets/images/products/s3.jpg', item: 'Frisbee', cost: 2 },
          { img: '/assets/images/products/s4.jpg', item: 'Sunscreen', cost: 4 },
          { img: '/assets/images/products/s5.jpg', item: 'Cooler', cost: 25 },
          { img: '/assets/images/products/s6.jpg', item: 'Swim suit', cost: 15 },
        ];
      
        /** Gets the total cost of all transactions. */
        getTotalCost(): any {
          return this.transactions
            .map((t) => t.cost)
            .reduce((acc, value) => acc + value, 0);
        }

    }
`,Gt=`  import { Component, OnInit } from '@angular/core';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatTableModule } from '@angular/material/table';
    import { MatDividerModule } from '@angular/material/divider';

    export interface PeriodicElement {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const ELEMENT_DATA: PeriodicElement[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
    ];

    /**
     * @title sticky header table */
     */
    @Component({
      selector: 'app-sticky-header-footer-table',
        imports: [MatCardModule, MatTableModule, CommonModule, MatDividerModule],
        templateUrl: './sticky-header-footer-table.component.html',
        styleUrls: ['./sticky-header-footer-table.component.scss'],
    })
    export class AppStickyHeaderFooterTableComponent {

      displayedColumns1 = ['assigned', 'name', 'priority', 'budget'];
      dataSource = ELEMENT_DATA;

    }
`;function Yn(e,o){e&1&&(ya$1(0,"th",30),FN(1," Item "),nf());}function Gn(e,o){if(e&1&&(ya$1(0,"td",31)(1,"div",32),cD(2,"img",33),ya$1(3,"span",34),FN(4),nf()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.img,Iy),sS(2),uf("",t.item," ");}}function Qn(e,o){e&1&&(ya$1(0,"td",35),FN(1,"Total"),nf());}function qn(e,o){e&1&&(ya$1(0,"th",36),FN(1," Cost "),nf());}function Kn(e,o){if(e&1&&(ya$1(0,"td",37),FN(1),sA(2,"currency"),nf()),e&2){let t=o.$implicit;sS(),uf(" ",cA(2,1,t.cost)," ");}}function Xn(e,o){if(e&1&&(ya$1(0,"td",38),FN(1),sA(2,"currency"),nf()),e&2){let t=rN();sS(),uf(" ",cA(2,1,t.getTotalCost())," ");}}function Zn(e,o){e&1&&cD(0,"tr",39);}function el(e,o){e&1&&cD(0,"tr",40);}function tl(e,o){e&1&&cD(0,"tr",41);}function il(e,o){e&1&&(ya$1(0,"th",42),FN(1," Assigned "),nf());}function al(e,o){if(e&1&&(ya$1(0,"td",31)(1,"div",43),cD(2,"img",44),ya$1(3,"div",45)(4,"h6",46),FN(5),nf(),ya$1(6,"span",47),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function ol(e,o){e&1&&(ya$1(0,"th",48),FN(1," Name "),nf());}function nl(e,o){if(e&1&&(ya$1(0,"td",49),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName," ");}}function ll(e,o){e&1&&(ya$1(0,"th",48),FN(1," Priority "),nf());}function rl(e,o){if(e&1&&(ya$1(0,"span",50),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function ml(e,o){if(e&1&&(ya$1(0,"span",51),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function sl(e,o){if(e&1&&(ya$1(0,"span",52),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function pl(e,o){if(e&1&&(ya$1(0,"span",53),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function dl(e,o){if(e&1&&(ya$1(0,"span",54),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function cl(e,o){if(e&1&&(ya$1(0,"td",37),jM(1,rl,3,3,"span",50),jM(2,ml,3,3,"span",51),jM(3,sl,3,3,"span",52),jM(4,pl,3,3,"span",53),jM(5,dl,3,3,"span",54),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function ul(e,o){e&1&&(ya$1(0,"th",48),FN(1," Budget "),nf());}function hl(e,o){if(e&1&&(ya$1(0,"td",49),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function gl(e,o){e&1&&cD(0,"tr",39);}function fl(e,o){e&1&&cD(0,"tr",40);}var bl=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"},{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"}],Qt=(()=>{class e{getTotalCost(){return this.transactions.map(t=>t.cost).reduce((t,s)=>t+s,0)}constructor(){this.codeForStickyFooterTable=Ut,this.codeForStickyFooterTableTs=Yt,this.codeForStickyHeaderTable=zt,this.codeForStickyHeaderTableTs=Gt,this.displayedColumns1=["assigned","name","priority","budget"],this.dataSource=bl,this.displayedColumns=["item","cost"],this.transactions=[{img:"/assets/images/products/s1.jpg",item:"Beach ball",cost:4},{img:"/assets/images/products/s2.jpg",item:"Towel",cost:5},{img:"/assets/images/products/s3.jpg",item:"Frisbee",cost:2},{img:"/assets/images/products/s4.jpg",item:"Sunscreen",cost:4},{img:"/assets/images/products/s5.jpg",item:"Cooler",cost:25},{img:"/assets/images/products/s6.jpg",item:"Swim suit",cost:15}];}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-sticky-header-footer-table"]],decls:62,vars:15,consts:[[1,"flex","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"relative","example-container","h-[270px]","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","item"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["mat-footer-cell","","class","ps-0 font-semibold",4,"matFooterCellDef"],["matColumnDef","cost"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-base",4,"matHeaderCellDef"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["mat-footer-cell","","class","whitespace-nowrap",4,"matFooterCellDef"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["class","font-bold","mat-footer-row","",4,"matFooterRowDef","matFooterRowDefSticky"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matColumnDef","assigned"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["matColumnDef","name"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["mat-cell","","class","text-sm whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["matColumnDef","budget"],["mat-header-row","",4,"matHeaderRowDef","matHeaderRowDefSticky"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center","gap-3"],["alt","product","width","45",1,"rounded-md",3,"src"],[1,"text-base","font-semibold"],["mat-footer-cell","",1,"ps-0","font-semibold"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-base"],["mat-cell","",1,"whitespace-nowrap"],["mat-footer-cell","",1,"whitespace-nowrap"],["mat-header-row",""],["mat-row",""],["mat-footer-row","",1,"font-bold"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-sm","font-semibold"],[1,"text-xs"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-cell","",1,"text-sm","whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"]],template:function(s,r){s&1&&(ya$1(0,"div",0)(1,"app-code-view",1)(2,"h4",2),FN(3," Sticky Footer table "),ya$1(4,"span",3),FN(5,"Fixed footer with total items"),nf()(),ya$1(6,"div",4)(7,"div",5)(8,"table",6),af(9,7),Yv(10,Yn,2,0,"th",8)(11,Gn,5,2,"td",9)(12,Qn,2,0,"td",10),$a$1(),af(13,11),Yv(14,qn,2,0,"th",12)(15,Kn,3,3,"td",13)(16,Xn,3,3,"td",14),$a$1(),Yv(17,Zn,1,0,"tr",15)(18,el,1,0,"tr",16)(19,tl,1,0,"tr",17),nf()()(),ya$1(20,"div",18)(21,"pre"),FN(22,"      "),cD(23,"code",19),FN(24,`
    `),nf()(),ya$1(25,"div",20)(26,"pre"),FN(27,"      "),cD(28,"code",21),FN(29,`
    `),nf()()(),ya$1(30,"app-code-view",1)(31,"h4",2),FN(32," Sticky header table "),ya$1(33,"span",3),FN(34,"Fixed header"),nf()(),ya$1(35,"div",4)(36,"div",5)(37,"table",6),af(38,22),Yv(39,il,2,0,"th",23)(40,al,8,3,"td",9),$a$1(),af(41,24),Yv(42,ol,2,0,"th",25)(43,nl,2,1,"td",26),$a$1(),af(44,27),Yv(45,ll,2,0,"th",25)(46,cl,6,5,"td",13),$a$1(),af(47,28),Yv(48,ul,2,0,"th",25)(49,hl,2,1,"td",26),$a$1(),Yv(50,gl,1,0,"tr",29)(51,fl,1,0,"tr",16),nf()()(),ya$1(52,"div",18)(53,"pre"),FN(54,"      "),cD(55,"code",19),FN(56,`
    `),nf()(),ya$1(57,"div",20)(58,"pre"),FN(59,"      "),cD(60,"code",21),FN(61,`
    `),nf()()()()),s&2&&(sS(),aD("isTitle",true),sS(7),aD("dataSource",r.transactions),sS(9),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(),aD("matFooterRowDef",r.displayedColumns)("matFooterRowDefSticky",true),sS(4),aD("highlight",r.codeForStickyFooterTable),sS(5),aD("highlightAuto",r.codeForStickyFooterTableTs),sS(2),aD("isTitle",true),sS(7),aD("dataSource",r.dataSource),sS(13),aD("matHeaderRowDef",r.displayedColumns1)("matHeaderRowDefSticky",true),sS(),aD("matRowDefColumns",r.displayedColumns1),sS(4),aD("highlight",r.codeForStickyHeaderTable),sS(5),aD("highlightAuto",r.codeForStickyHeaderTableTs));},dependencies:[Ib,br,ar,lr,fr,dr,sr,_r,cr,pr,mr,ur,hr,gr,vr,yr,MI,Jn$1,oe,he,le,_,yx,bx],encapsulation:2});}}return e})();var qt=`  <mat-label class="text-sm font-semibold block mb-2 mt-4">Filter</mat-label>
    <mat-form-field appearance="outline" class="w-full">
      <input matInput (keyup)="applyFilter($event)" placeholder="Ex. ium" #input>
    </mat-form-field>

    <div class="relative overflow-auto mt-7.5">
      <table mat-table [dataSource]="dataSource" class="min-w-full">
        <!-- Position Column -->
        <ng-container matColumnDef="assigned">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm pl-0">
            Assigned
          </th>
          <td mat-cell *matCellDef="let element" class="pl-0 whitespace-nowrap">
            <div class="flex items-center">
              <img [src]="element.imagePath" alt="users" width="40" class="rounded-full" />
              <div class="ml-4">
                <h6 class="mat-subtitle-1 text-sm font-semibold">
                  {{ element.uname }}
                </h6>
                <span class="text-sm">
                  {{ element.position }}
                </span>
              </div>
            </div>
          </td>
        </ng-container>

        <!-- Name Column -->
        <ng-container matColumnDef="name">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Name
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.productName }}
          </td>
        </ng-container>

        <!-- Weight Column -->
        <ng-container matColumnDef="priority">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Priority
          </th>
          <td mat-cell *matCellDef="let element" class="whitespace-nowrap">
            @if(element.priority == 'low') {
            <span class="bg-light-secondary text-secondary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'medium') {
            <span class="bg-light-primary text-primary rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'high') {
            <span class="bg-light-warning text-warning rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'critical') {
            <span class="bg-light-error text-error rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }

            @if(element.priority == 'moderate') {
            <span class="bg-light-success text-success rounded-md font-semibold px-1.5 py-1 text-xs">
              {{ element.priority | titlecase }}
            </span>
            }
          </td>
        </ng-container>

        <!-- Symbol Column -->
        <ng-container matColumnDef="budget">
          <th mat-header-cell *matHeaderCellDef class="font-semibold mat-subtitle-1 text-sm">
            Budget
          </th>
          <td mat-cell *matCellDef="let element" class="text-sm whitespace-nowrap">
            {{ element.budget }}k
          </td>
        </ng-container>

        <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
        <tr mat-row *matRowDef="let row; columns: displayedColumns"></tr>

        <!-- Row shown when there is no matching data. -->
        <tr class="mat-row" *matNoDataRow>
          <td class="mat-cell" colspan="4" class="whitespace-nowrap">
            No data matching the filter "{{ input.value }}"
          </td>
        </tr>
      </table>
    </div>
`;var Kt=`  import { Component, OnInit } from '@angular/core';
    import { MatTableDataSource, MatTableModule } from '@angular/material/table';
    import { CommonModule } from '@angular/common';
    import { MatCardModule } from '@angular/material/card';
    import { MatFormFieldModule } from '@angular/material/form-field';
    import { MatInputModule } from '@angular/material/input';
    import { MatDividerModule } from '@angular/material/divider';


    export interface productsData {
      id: number;
      imagePath: string;
      uname: string;
      position: string;
      productName: string;
      budget: number;
      priority: string;
    }

    const ELEMENT_DATA: productsData[] = [
      {
        id: 1,
        imagePath: 'assets/images/profile/user-1.jpg',
        uname: 'Sunil Joshi',
        position: 'Web Designer',
        productName: 'Elite Admin',
        budget: 3.9,
        priority: 'low',
      },
      {
        id: 2,
        imagePath: 'assets/images/profile/user-2.jpg',
        uname: 'Andrew McDownland',
        position: 'Project Manager',
        productName: 'Real Homes Theme',
        budget: 24.5,
        priority: 'medium',
      },
      {
        id: 3,
        imagePath: 'assets/images/profile/user-3.jpg',
        uname: 'Christopher Jamil',
        position: 'Project Manager',
        productName: 'MedicalPro Theme',
        budget: 12.8,
        priority: 'high',
      },
      {
        id: 4,
        imagePath: 'assets/images/profile/user-4.jpg',
        uname: 'Nirav Joshi',
        position: 'Frontend Engineer',
        productName: 'Hosting Press HTML',
        budget: 2.4,
        priority: 'critical',
      },
    ];

    /**
     * @title expand table */
     */
    @Component({
    selector: 'app-expand-table',
      selector: 'app-filterable-table',
        imports: [
          MatTableModule,
          MatCardModule,
          MatFormFieldModule,
          CommonModule,
          MatInputModule,
          MatDividerModule,
          Highlight,
          HighlightAuto,
          HighlightLineNumbers,
          AppCodeViewComponent,
        ],
        templateUrl: './filterable-table.component.html',
    })
    export class AppFilterableTableComponent {

      displayedColumns: string[] = ['assigned', 'name', 'priority', 'budget'];
        dataSource = new MatTableDataSource(ELEMENT_DATA);
      
        applyFilter(event: Event) {
          const filterValue = (event.target as HTMLInputElement).value;
          this.dataSource.filter = filterValue.trim().toLowerCase();
        }

    }
`;function Cl(e,o){e&1&&(ya$1(0,"th",26),FN(1," Assigned "),nf());}function xl(e,o){if(e&1&&(ya$1(0,"td",27)(1,"div",28),cD(2,"img",29),ya$1(3,"div",30)(4,"h6",31),FN(5),nf(),ya$1(6,"span",32),FN(7),nf()()()()),e&2){let t=o.$implicit;sS(2),aD("src",t.imagePath,Iy),sS(3),uf(" ",t.uname," "),sS(2),uf(" ",t.position," ");}}function _l(e,o){e&1&&(ya$1(0,"th",33),FN(1," Name "),nf());}function Tl(e,o){if(e&1&&(ya$1(0,"td",34),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" ",t.productName," ");}}function wl(e,o){e&1&&(ya$1(0,"th",33),FN(1," Priority "),nf());}function yl(e,o){if(e&1&&(ya$1(0,"span",36),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Ml(e,o){if(e&1&&(ya$1(0,"span",37),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Sl(e,o){if(e&1&&(ya$1(0,"span",38),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function Dl(e,o){if(e&1&&(ya$1(0,"span",39),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function vl(e,o){if(e&1&&(ya$1(0,"span",40),FN(1),sA(2,"titlecase"),nf()),e&2){let t=rN().$implicit;sS(),uf(" ",cA(2,1,t.priority)," ");}}function El(e,o){if(e&1&&(ya$1(0,"td",35),jM(1,yl,3,3,"span",36),jM(2,Ml,3,3,"span",37),jM(3,Sl,3,3,"span",38),jM(4,Dl,3,3,"span",39),jM(5,vl,3,3,"span",40),nf()),e&2){let t=o.$implicit;sS(),BM(t.priority=="low"?1:-1),sS(),BM(t.priority=="medium"?2:-1),sS(),BM(t.priority=="high"?3:-1),sS(),BM(t.priority=="critical"?4:-1),sS(),BM(t.priority=="moderate"?5:-1);}}function Al(e,o){e&1&&(ya$1(0,"th",33),FN(1," Budget "),nf());}function Pl(e,o){if(e&1&&(ya$1(0,"td",34),FN(1),nf()),e&2){let t=o.$implicit;sS(),uf(" $",t.budget,"k ");}}function Hl(e,o){e&1&&cD(0,"tr",41);}function Rl(e,o){e&1&&cD(0,"tr",42);}function Nl(e,o){if(e&1&&(ya$1(0,"tr",43)(1,"td",44),FN(2),nf()()),e&2){rN();let t=dN(10);sS(2),uf(' No data matching the filter "',t.value,'" ');}}var Il=[{id:1,imagePath:"assets/images/profile/user-1.jpg",uname:"Sunil Joshi",position:"Web Designer",productName:"Elite Admin",budget:3.9,priority:"low"},{id:2,imagePath:"assets/images/profile/user-2.jpg",uname:"Andrew McDownland",position:"Project Manager",productName:"Real Homes Theme",budget:24.5,priority:"medium"},{id:3,imagePath:"assets/images/profile/user-3.jpg",uname:"Christopher Jamil",position:"Project Manager",productName:"MedicalPro Theme",budget:12.8,priority:"high"},{id:4,imagePath:"assets/images/profile/user-4.jpg",uname:"Nirav Joshi",position:"Frontend Engineer",productName:"Hosting Press HTML",budget:2.4,priority:"critical"}],Xt=(()=>{class e{applyFilter(t){let s=t.target.value;this.dataSource.filter=s.trim().toLowerCase();}constructor(){this.codeForFilterableTable=qt,this.codeForFilterableTableTs=Kt,this.displayedColumns=["assigned","name","priority","budget"],this.dataSource=new di$1(Il);}ngOnInit(){}static{this.\u0275fac=function(s){return new(s||e)};}static{this.\u0275cmp=$_({type:e,selectors:[["app-filterable-table"]],decls:38,vars:6,consts:[["input",""],[3,"isTitle"],["Ctitle",""],[1,"text-sm","font-normal","block"],["output",""],[1,"text-sm","font-semibold","block","mb-2","mt-4"],["appearance","outline",1,"w-full"],["matInput","","placeholder","Ex. ium",3,"keyup"],[1,"relative","overflow-auto"],["mat-table","",1,"min-w-full",3,"dataSource"],["matColumnDef","assigned"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm ps-0",4,"matHeaderCellDef"],["mat-cell","","class","ps-0 whitespace-nowrap",4,"matCellDef"],["matColumnDef","name"],["mat-header-cell","","class","font-semibold mat-subtitle-1 text-sm",4,"matHeaderCellDef"],["mat-cell","","class","text-sm whitespace-nowrap",4,"matCellDef"],["matColumnDef","priority"],["mat-cell","","class","whitespace-nowrap",4,"matCellDef"],["matColumnDef","budget"],["mat-header-row","",4,"matHeaderRowDef"],["mat-row","",4,"matRowDef","matRowDefColumns"],["class","mat-row",4,"matNoDataRow"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm","ps-0"],["mat-cell","",1,"ps-0","whitespace-nowrap"],[1,"flex","items-center"],["alt","users","width","40",1,"rounded-full",3,"src"],[1,"ms-4"],[1,"mat-subtitle-1","text-sm","font-semibold"],[1,"text-xs"],["mat-header-cell","",1,"font-semibold","mat-subtitle-1","text-sm"],["mat-cell","",1,"text-sm","whitespace-nowrap"],["mat-cell","",1,"whitespace-nowrap"],[1,"bg-light-secondary","text-secondary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-primary","text-primary","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-warning","text-warning","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-error","text-error","rounded-md","font-semibold","px-1.5","py-1","text-xs"],[1,"bg-light-success","text-success","rounded-md","font-semibold","px-1.5","py-1","text-xs"],["mat-header-row",""],["mat-row",""],[1,"mat-row"],["colspan","4",1,"whitespace-nowrap"]],template:function(s,r){s&1&&(ya$1(0,"app-code-view",1)(1,"h4",2),FN(2," Filterable table "),ya$1(3,"span",3),FN(4,"search your items"),nf()(),ya$1(5,"div",4)(6,"mat-label",5),FN(7,"Filter"),nf(),ya$1(8,"mat-form-field",6)(9,"input",7,0),mD("keyup",function(Q){return r.applyFilter(Q)}),nf()(),ya$1(11,"div",8)(12,"table",9),af(13,10),Yv(14,Cl,2,0,"th",11)(15,xl,8,3,"td",12),$a$1(),af(16,13),Yv(17,_l,2,0,"th",14)(18,Tl,2,1,"td",15),$a$1(),af(19,16),Yv(20,wl,2,0,"th",14)(21,El,6,5,"td",17),$a$1(),af(22,18),Yv(23,Al,2,0,"th",14)(24,Pl,2,1,"td",15),$a$1(),Yv(25,Hl,1,0,"tr",19)(26,Rl,1,0,"tr",20)(27,Nl,3,1,"tr",21),nf()()(),ya$1(28,"div",22)(29,"pre"),FN(30,"      "),cD(31,"code",23),FN(32,`
    `),nf()(),ya$1(33,"div",24)(34,"pre"),FN(35,"      "),cD(36,"code",25),FN(37,`
    `),nf()()()),s&2&&(aD("isTitle",true),sS(12),aD("dataSource",r.dataSource),sS(13),aD("matHeaderRowDef",r.displayedColumns),sS(),aD("matRowDefColumns",r.displayedColumns),sS(5),aD("highlight",r.codeForFilterableTable),sS(5),aD("highlightAuto",r.codeForFilterableTableTs));},dependencies:[br,ar,lr,fr,dr,sr,_r,mr,ur,gr,vr,wr,Ib,$t$1,Oa$1,tr,MI,eg,Jp,Jn$1,oe,he,le,_,yx],encapsulation:2});}}return e})();var Mp=[{path:"",children:[{path:"basic-table",component:st,data:{title:"Basic Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Basic Table"}]}},{path:"dynamic-table",component:ct,data:{title:"Dynamic Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Dynamic Table"}]}},{path:"expand-table",component:gt,data:{title:"Expand Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Expand Table"}]}},{path:"filterable-table",component:Xt,data:{title:"Filterable Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Filterable Table"}]}},{path:"footer-row-table",component:Ct,data:{title:"Footer Row Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Footer Row Table"}]}},{path:"http-table",component:wt,data:{title:"HTTP Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"HTTP Table"}]}},{path:"mix-table",component:Dt,data:{title:"Mix Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Mix Table"}]}},{path:"multi-header-footer-table",component:At,data:{title:"Multi Header Footer Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Multi Header Footer Table"}]}},{path:"pagination-table",component:Rt,data:{title:"Pagination Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Pagination Table"}]}},{path:"row-context-table",component:Ft,data:{title:"Row Context Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Row Context Table"}]}},{path:"selection-table",component:Bt,data:{title:"Selection Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Selection Table"}]}},{path:"sortable-table",component:$t,data:{title:"Sortable Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Sortable Table"}]}},{path:"sticky-column-table",component:Wt,data:{title:"Sticky Column Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Sticky Column Table"}]}},{path:"sticky-header-footer-table",component:Qt,data:{title:"Sticky Header Footer Table",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Sticky Header Footer Table"}]}}]}];export{Mp as TablesRoutes};