import {t as te,Z as Ze,W as We}from'./chunk-rsj0WGgk.js';import {_}from'./chunk-1jxuL18a.js';import {$ as $_,eL as yr,cf as Up,Q as Qf,K as Kf,V as ya$1,k as ka$1,I as Ib,a as Eb,D as Db,M as Mb,T as Ya$1,aO as oe,aP as he,y as ya$2,F as FN,n as nf,c as cD,a8 as mD,s as sS,d as aD,eB as jn$1,bx as Vn$1,by as zt,bz as zn$1,bA as Kt,bB as Hn$1,eM as Kn$1,bk as $t,O as Oa$1,aB as tr$1,bv as eg,a1 as Jp,bl as Na$1,C as S,ac as uf,bp as qN,br as Sl,e as ED,g as cN,u as uN,aX as Po$1,au as ht,bO as g,ez as Di$1,cY as Ut,dd as P,eN as Qt,de as Kt$1,df as Wt,eO as vt,eP as mt,dg as Nt,eQ as ut,eR as Xi$1,aD as Vh,aG as Dh,aK as Ph,aL as Tl,U as UM,ab as HM,aR as t_,W as dN,b as $M,aS as r_,eS as D3,ct as xn$1,a4 as W,X as Xa$1,h as Si,c4 as rn$1,i as sm,cD as Tr,aF as jo$1,b0 as Al,bm as QM,b2 as GD,bn as kh,b3 as jN,bo as Ph$1,a9 as jM,b4 as $D,aa as BM,eT as sr$1,eU as uh,eV as Os,cb as _h,eW as Es,cc as Is,eX as gh,c9 as Yn$1,cd as ar$1,ce as nr$1,E as Eg,cg as Ex,cS as Jn$1,j as Ad,eA as rn$2,ev as to,cP as Fi$1,cQ as KN,w as wr,t as tu,eY as Fl,eZ as qa$1,db as Rc,dc as Wa$1,bw as Ya$2,a_ as Mo,a$ as ja$1,ew as En$1,ex as In$1,a2 as Gn$1,Z as nn$1,d1 as Il,e_ as qn$1,e$ as Ao,ax as Wl,bs as $e,aE as Oh,aH as Sh,aI as ra$1,aJ as Ht,aC as Mt,aM as Ut$1,aN as Ll,f0 as zo$1,ad as VD,cH as Xl,cR as pb,f as fb,A as An$1,f1 as Cn$1,d7 as Tn$1,P as wn$1,R as Xa$2,f2 as Sn$1,f3 as Ka$1,f4 as Rn$1,Y as Yv,f5 as er$1,c8 as zm,cv as rs,bi as nr$2,f6 as ii,cI as Ye,aj as rN,dD as iD,al as sD,dj as ti,dk as Pl,dC as n_,dm as a_,ds as r_$1,dl as i_,af as sA,ai as cA,d3 as uA}from'./main-V7QBJHRX.js';import {HighlightLineNumbers as le}from'./chunk-CxEeylv5.js';var et=`  import {Component} from '@angular/core';
    import {MatBadgeModule} from '@angular/material/badge';

    /**
     * @title Badge overview
     */
    @Component({
        selector: 'badge-overview-example',
        templateUrl: 'badge-overview-example.html',
        styleUrl: 'badge-overview-example.css',
        imports: [MatBadgeModule],
    })
    export class AppTextWithBadgeComponent {
        
    }
`,Pi=`  import {Component} from '@angular/core';
    import {MatBadgeModule} from '@angular/material/badge';
    import { MatButtonModule } from '@angular/material/button';

    /**
     * @title Badge overview
     */
    @Component({
        selector: 'badge-overview-example',
        templateUrl: 'badge-overview-example.html',
        styleUrl: 'badge-overview-example.css',
        imports: [MatBadgeModule, MatButtonModule],
    })
    export class AppTextWithBadgeComponent {
        
    }
`,wi=`  import {Component} from '@angular/core';
    import {MatBadgeModule} from '@angular/material/badge';
    import { MatButtonModule } from '@angular/material/button';

    /**
     * @title Badge overview
     */
    @Component({
        selector: 'badge-overview-example',
        templateUrl: 'badge-overview-example.html',
        styleUrl: 'badge-overview-example.css',
        imports: [MatBadgeModule, MatButtonModule],
    })
    export class AppTextWithBadgeComponent {
        toggleBadgeVisibility() {
            this.hidden = !this.hidden;
        }
    }
`;var Di=`  <div matBadge="4" matBadgeOverlap="false" class="inline">
            Text with a badge
        </div>
`,Li=`   <div matBadge="1" matBadgeSize="small" class="inline">
            Text with small badge
          </div>
          <div matBadge="1" matBadgeSize="large" class="inline">
            Text with large badge
          </div>
`,Ni=`   <p>
    Button with a badge on the left
    <button
        mat-flat-button
        color="primary"
        matBadge="8"
        matBadgePosition="before"
        matBadgeColor="accent"
    >
        Action
    </button>
    </p>
`,Fi=`  <p>
            Icon with a badge
            <mat-icon matBadge="15" matBadgeColor="warn">home</mat-icon>
          </p>
`,Bi=`  <p>
            Button toggles badge visibility
            <button
              mat-flat-button
              color="primary"
              matBadge="7"
              [matBadgeHidden]="hidden"
              (click)="toggleBadgeVisibility()"
            >
              Hide
            </button>
          </p>
`;var ki=(()=>{class l{constructor(){this.hidden=false,this.codeForTextBadge=Di,this.codeForTextBadgeTs=et,this.codeForSizeBadge=Li,this.codeForSizeBadgeTs=et,this.codeForButtonBadge=Ni,this.codeForButtonBadgeTs=Pi,this.codeForIconBadge=Fi,this.codeForIconBadgeTs=et,this.codeForButtonTogglesBadge=Bi,this.codeForButtonTogglesBadgeTs=wi;}ngOnInit(){}toggleBadgeVisibility(){this.hidden=!this.hidden;}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-badge"]],decls:85,vars:11,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6","flex","items-center","justify-between"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],["output",""],["matBadge","4","matBadgeOverlap","false",1,"inline"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matBadge","1","matBadgeSize","small",1,"inline"],["matBadge","1","matBadgeSize","large",1,"inline"],["mat-flat-button","","color","primary","matBadge","8","matBadgePosition","before","matBadgeColor","accent"],[1,""],["matBadge","15","matBadgeColor","warn"],["mat-flat-button","","color","primary","matBadge","7",3,"click","matBadgeHidden"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Badges"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view")(6,"div",4)(7,"div",5),FN(8," Text with a badge "),nf()(),ya$2(9,"div",6)(10,"pre"),FN(11,"          "),cD(12,"code",7),FN(13,`
        `),nf()(),ya$2(14,"div",8)(15,"pre"),FN(16,"          "),cD(17,"code",9),FN(18,`
        `),nf()()(),ya$2(19,"app-code-view")(20,"div",4)(21,"div",10),FN(22," Text with small badge "),nf(),cD(23,"br")(24,"br"),ya$2(25,"div",11),FN(26," Text with large badge "),nf()(),ya$2(27,"div",6)(28,"pre"),FN(29,"          "),cD(30,"code",7),FN(31,`
        `),nf()(),ya$2(32,"div",8)(33,"pre"),FN(34,"          "),cD(35,"code",9),FN(36,`
        `),nf()()(),ya$2(37,"app-code-view")(38,"div",4)(39,"p"),FN(40," Button with a badge on the left "),ya$2(41,"button",12),FN(42," Action "),nf()()(),ya$2(43,"div",6)(44,"pre"),FN(45,"          "),cD(46,"code",7),FN(47,`
        `),nf()(),ya$2(48,"div",8)(49,"pre"),FN(50,"          "),cD(51,"code",9),FN(52,`
        `),nf()()(),ya$2(53,"app-code-view")(54,"div",4)(55,"p",13),FN(56," Icon with a badge "),ya$2(57,"mat-icon",14),FN(58,"home"),nf()()(),ya$2(59,"div",6)(60,"pre"),FN(61,"          "),cD(62,"code",7),FN(63,`
        `),nf()(),ya$2(64,"div",8)(65,"pre"),FN(66,"          "),cD(67,"code",9),FN(68,`
        `),nf()()(),ya$2(69,"app-code-view")(70,"div",4)(71,"p"),FN(72," Button toggles badge visibility "),ya$2(73,"button",15),mD("click",function(){return a.toggleBadgeVisibility()}),FN(74," Hide "),nf()()(),ya$2(75,"div",6)(76,"pre"),FN(77,"          "),cD(78,"code",7),FN(79,`
        `),nf()(),ya$2(80,"div",8)(81,"pre"),FN(82,"          "),cD(83,"code",9),FN(84,`
        `),nf()()()()()),m&2&&(sS(12),aD("highlight",a.codeForTextBadge),sS(5),aD("highlightAuto",a.codeForTextBadgeTs),sS(13),aD("highlight",a.codeForSizeBadge),sS(5),aD("highlightAuto",a.codeForSizeBadgeTs),sS(11),aD("highlight",a.codeForButtonBadge),sS(5),aD("highlightAuto",a.codeForButtonBadgeTs),sS(11),aD("highlight",a.codeForIconBadge),sS(5),aD("highlightAuto",a.codeForTextBadgeTs),sS(6),aD("matBadgeHidden",a.hidden),sS(5),aD("highlight",a.codeForButtonTogglesBadge),sS(5),aD("highlightAuto",a.codeForButtonTogglesBadgeTs));},dependencies:[yr,Up,Qf,Kf,ya$1,ka$1,Ib,Eb,Db,Mb,Ya$1,oe,he,le,_],encapsulation:2});}}return l})();var st=`  import {Component} from '@angular/core';
    import { MatChipsModule } from '@angular/material/chips';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-chips',
          templateUrl: './chips.component.html',
          styleUrls: ['./chips.component.scss'],
          imports: [
            MatChipsModule,
          ],
          changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class AppChipsComponent {
        
    }
`,Oi=`  import {Component} from '@angular/core';
    import { MatChipsModule } from '@angular/material/chips';
    import { CdkDrag, CdkDragDrop, CdkDropList, moveItemInArray } from '@angular/cdk/drag-drop';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-chips',
          templateUrl: './chips.component.html',
          styleUrls: ['./chips.component.scss'],
          imports: [
            MatChipsModule,
            CdkDropList,
            CdkDragDrop,
            CdkDrag,
          ],
          changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class AppChipsComponent {
        // drag n drop
          readonly vegetables = signal<Vegetable[]>([
            { name: 'apple' },
            { name: 'banana' },
            { name: 'strawberry' },
            { name: 'orange' },
            { name: 'kiwi' },
            { name: 'cherry' },
          ]);
        
          drop(event: CdkDragDrop<Vegetable[]>) {
            this.vegetables.update((vegetables) => {
              moveItemInArray(vegetables, event.previousIndex, event.currentIndex);
              return [...vegetables];
            });
          }
    }
    function isDragDrop(object: any): object is CdkDragDrop<string[]> {
      return 'previousIndex' in object;
    }
`,Ri=`  import {Component} from '@angular/core';
    import { MatChipsModule } from '@angular/material/chips';
    import { CdkDrag, CdkDragDrop, CdkDropList, moveItemInArray } from '@angular/cdk/drag-drop';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-chips',
          templateUrl: './chips.component.html',
          styleUrls: ['./chips.component.scss'],
          imports: [
            MatChipsModule,
            CdkDropList,
            CdkDragDrop,
            CdkDrag,
          ],
          changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class AppChipsComponent {
        //
        // Stacked
        //
        readonly bestBoys: string[] = ['Samoyed', 'Akita Inu', 'Alaskan Malamute', 'Siberian Husky'];
    }
`,Hi=`  import {Component} from '@angular/core';
    import { MatChipEditedEvent, MatChipInputEvent, MatChipsModule } from '@angular/material/chips';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-chips',
          templateUrl: './chips.component.html',
          styleUrls: ['./chips.component.scss'],
          imports: [
            MatChipsModule,
          ],
          changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class AppChipsComponent {
        //
        //  chips with input
        //
        addOnBlur = true;
        readonly separatorKeysCodes = [ENTER, COMMA] as const;
        fruits: Fruit[] = [{ name: 'Lemon' }, { name: 'Lime' }, { name: 'Apple' }];
      
        add(event: MatChipInputEvent): void {
          const value = (event.value || '').trim();
      
          // Add our fruit
          if (value) {
            this.fruits.push({ name: value });
          }
      
          // Clear the input value
          event.chipInput!.clear();
        }
      
        remove(fruit: Fruit): void {
          const index = this.fruits.indexOf(fruit);
      
          if (index >= 0) {
            this.fruits.splice(index, 1);
          }
        }
      
        edit(fruit: Fruit, event: MatChipEditedEvent) {
          const value = event.value.trim();
      
          // Remove fruit if it no longer has a name
          if (!value) {
            this.remove(fruit);
            return;
          }
      
          // Edit existing fruit
          const index = this.fruits.indexOf(fruit);
          if (index >= 0) {
            this.fruits[index].name = value;
          }
        }
`,Gi=`  import {Component} from '@angular/core';
    import { MatChipEditedEvent, MatChipInputEvent, MatChipsModule } from '@angular/material/chips';
    import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-chips',
          templateUrl: './chips.component.html',
          styleUrls: ['./chips.component.scss'],
          imports: [
            MatChipsModule,
            FormsModule,
            ReactiveFormsModule,
          ],
          changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class AppChipsComponent {
      // form control
      
        readonly keywords = signal(['angular', 'how-to', 'tutorial', 'accessibility']);
        readonly formControl = new FormControl(['angular']);
      
        announcer = inject(LiveAnnouncer);
      
        removeKeyword(keyword: string) {
          this.keywords.update(keywords => {
            const index = keywords.indexOf(keyword);
            if (index < 0) {
              return keywords;
            }
      
            keywords.splice(index, 1);
            this.announcer.announce('removed keyword');
            return [...keywords];
          });
        }
      
        addForm(event: MatChipInputEvent): void {
          const value = (event.value || '').trim();
      
          // Add our keyword
          if (value) {
            this.keywords.update(keywords => [...keywords, value]);
          }
      
          // Clear the input value
          event.chipInput!.clear();
        }
    }
`;var Wi=`  <mat-chip-listbox aria-label="Fish selection">
                <mat-chip-option class="text-sm" color="primary">One fish</mat-chip-option>
                <mat-chip-option class="text-sm">Two fish</mat-chip-option>
                <mat-chip-option class="text-sm" color="accent" selected>Accent fish</mat-chip-option>
                <mat-chip-option class="text-sm" color="warn">Warn fish</mat-chip-option>
              </mat-chip-listbox>
`,Vi=`   <mat-chip-set aria-label="Dog selection">
                <mat-chip class="text-sm">
                  <img matChipAvatar src="/assets/images/profile/user-1.jpg" alt="Photo of a Shiba Inu" />
                  Anderson
                </mat-chip>
                <mat-chip class="text-sm" color="primary">
                  <img matChipAvatar src="/assets/images/profile/user-2.jpg" alt="Photo of a Shiba Inu" />
                  Monty
                </mat-chip>
                <mat-chip class="text-sm" color="accent">
                  <img matChipAvatar src="/assets/images/profile/user-3.jpg" alt="Photo of a Shiba Inu" />
                  Mathew
                </mat-chip>
              </mat-chip-set>
`,Ui=`   <mat-chip-set class="example-chip" cdkDropList cdkDropListOrientation="horizontal"
              (cdkDropListDropped)="drop($event)">
              @for (vegetable of vegetables(); track vegetable.name) {
              <mat-chip class="example-box" cdkDrag>{{
                vegetable.name
                }}</mat-chip>
              }
`,zi=`   <mat-chip-listbox class="mat-mdc-chip-set-stacked" aria-label="Cutest dog breeds">
  @for (dog of bestBoys; track dog) {
    <mat-chip-option selected>{{dog}}</mat-chip-option>
  }
</mat-chip-listbox>
`,ji=`   <mat-form-field appearance="outline" class="w-full">
                <mat-label>Favorite Fruits</mat-label>
                <mat-chip-grid #chipGrid aria-label="Enter fruits">
                  @for(fruit of fruits; track fruit.name) {
                  <mat-chip-row (removed)="remove(fruit)" [editable]="true" (edited)="edit(fruit, $event)"
                    [aria-description]="'press enter to edit ' + fruit.name" class="text-sm">
                    {{ fruit.name }}
                    <button matChipRemove [attr.aria-label]="'remove ' + fruit.name">
                      <mat-icon>cancel</mat-icon>
                    </button>
                  </mat-chip-row>
                  }
  
                  <input placeholder="New fruit..." [matChipInputFor]="chipGrid"
                    [matChipInputSeparatorKeyCodes]="separatorKeysCodes" [matChipInputAddOnBlur]="addOnBlur"
                    (matChipInputTokenEnd)="add($event)" />
                </mat-chip-grid>
              </mat-form-field>
`,Ki=`   <mat-form-field appearance="outline" class="w-full">
                <mat-label>Favorite Fruits</mat-label>
                <mat-chip-grid #chipGrid aria-label="Enter fruits">
                  @for(fruit of fruits; track fruit.name) {
                  <mat-chip-row (removed)="remove(fruit)" [editable]="true" (edited)="edit(fruit, $event)"
                    [aria-description]="'press enter to edit ' + fruit.name" class="text-sm">
                    {{ fruit.name }}
                    <button matChipRemove [attr.aria-label]="'remove ' + fruit.name">
                      <mat-icon>cancel</mat-icon>
                    </button>
                  </mat-chip-row>
                  }
  
                  <input placeholder="New fruit..." [matChipInputFor]="chipGrid"
                    [matChipInputSeparatorKeyCodes]="separatorKeysCodes" [matChipInputAddOnBlur]="addOnBlur"
                    (matChipInputTokenEnd)="add($event)" />
                </mat-chip-grid>
              </mat-form-field>
`;var Xi=(l,c)=>c.name;function oo(l,c){if(l&1&&(ya$2(0,"mat-chip",26),FN(1),nf()),l&2){let s=c.$implicit;sS(),VD(s.name);}}function ro(l,c){if(l&1&&(ya$2(0,"mat-chip-option",28),FN(1),nf()),l&2){let s=c.$implicit;sS(),VD(s);}}function lo(l,c){if(l&1){let s=QM();ya$2(0,"mat-chip-row",41),mD("removed",function(){let a=kh(s).$implicit,d=rN();return Ph$1(d.remove(a))})("edited",function(a){let d=kh(s).$implicit,p=rN();return Ph$1(p.edit(d,a))}),FN(1),ya$2(2,"button",42)(3,"mat-icon"),FN(4,"cancel"),nf()()();}if(l&2){let s=c.$implicit;aD("editable",true),iD("aria-description","press enter to edit "+s.name),sS(),uf(" ",s.name," "),sS(),sD("aria-label","remove "+s.name);}}function mo(l,c){if(l&1){let s=QM();ya$2(0,"mat-chip-row",43),mD("removed",function(){let a=kh(s).$implicit,d=rN();return Ph$1(d.removeKeyword(a))}),FN(1),ya$2(2,"button",44)(3,"mat-icon"),FN(4,"cancel"),nf()()();}if(l&2){let s=c.$implicit;sS(),uf(" ",s," ");}}var Qi=(()=>{class l{constructor(){this.codeForBasicChips=Wi,this.codeForBasicChipsTs=st,this.codeForAvatarChips=Vi,this.codeForAvatarChipsTs=st,this.codeForDragDropChips=Ui,this.codeForDragDropChipsTs=Oi,this.codeForStackedChips=zi,this.codeForStackedChipsTs=Ri,this.codeForInputChips=ji,this.codeForInputChipsTs=Hi,this.codeForFormControlChips=Ki,this.codeForFormControlChipsTs=Gi,this.vegetables=Po$1([{name:"apple"},{name:"banana"},{name:"strawberry"},{name:"orange"},{name:"kiwi"},{name:"cherry"}]),this.bestBoys=["Samoyed","Akita Inu","Alaskan Malamute","Siberian Husky"],this.addOnBlur=true,this.separatorKeysCodes=[13,188],this.fruits=[{name:"Lemon"},{name:"Lime"},{name:"Apple"}],this.keywords=Po$1(["angular","how-to","tutorial","accessibility"]),this.formControl=new ht(["angular"]),this.announcer=g(Di$1);}drop(s){this.vegetables.update(m=>(te(m,s.previousIndex,s.currentIndex),[...m]));}add(s){let m=(s.value||"").trim();m&&this.fruits.push({name:m}),s.chipInput.clear();}remove(s){let m=this.fruits.indexOf(s);m>=0&&this.fruits.splice(m,1);}edit(s,m){let a=m.value.trim();if(!a){this.remove(s);return}let d=this.fruits.indexOf(s);d>=0&&(this.fruits[d].name=a);}removeKeyword(s){this.keywords.update(m=>{let a=m.indexOf(s);return a<0?m:(m.splice(a,1),this.announcer.announce(`removed ${s}`),[...m])});}addForm(s){let m=(s.value||"").trim();m&&this.keywords.update(a=>[...a,m]),s.chipInput.clear();}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-chips"]],decls:146,vars:24,consts:[["chipGrid",""],["formChip",""],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["aria-label","Fish selection"],["color","primary",1,"text-sm"],[1,"text-sm"],["color","accent","selected","",1,"text-sm"],["color","warn",1,"text-sm"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["aria-label","Dog selection"],["matChipAvatar","","src","/assets/images/profile/user-1.jpg","alt","Photo of a Shiba Inu"],["matChipAvatar","","src","/assets/images/profile/user-2.jpg","alt","Photo of a Shiba Inu"],["color","accent",1,"text-sm"],["matChipAvatar","","src","/assets/images/profile/user-3.jpg","alt","Photo of a Shiba Inu"],["cdkDropList","","cdkDropListOrientation","horizontal",1,"example-chip",3,"cdkDropListDropped"],["cdkDrag","",1,"example-box"],["aria-label","Cutest dog breeds",1,"mat-mdc-chip-set-stacked"],["selected",""],[1,"col-span-12"],["appearance","outline",1,"w-full"],["aria-label","Enter fruits"],[1,"text-sm",3,"editable","aria-description"],["placeholder","New fruit...",3,"matChipInputTokenEnd","matChipInputFor","matChipInputSeparatorKeyCodes","matChipInputAddOnBlur"],[1,"flex","gap-8"],["mat-stroked-button","","color","primary",3,"click"],["mat-raised-button","","color","primary",3,"click"],["appearance","outline",1,"w-full","mt-5"],["aria-label","Enter keywords",3,"formControl"],["placeholder","New keyword...",3,"matChipInputTokenEnd","matChipInputFor"],[1,"font-semibold"],[1,"text-sm",3,"removed","edited","editable","aria-description"],["matChipRemove",""],[3,"removed"],["matChipRemove","","aria-label","'remove ' + keyword"]],template:function(m,a){if(m&1&&(ya$2(0,"mat-card",2)(1,"div",3)(2,"mat-card-title",4),FN(3,"Chips"),nf()(),ya$2(4,"mat-card-content",5)(5,"div",6)(6,"div",7)(7,"app-code-view",8)(8,"h4",9),FN(9," Basic "),nf(),ya$2(10,"div",10)(11,"mat-chip-listbox",11)(12,"mat-chip-option",12),FN(13,"One fish"),nf(),ya$2(14,"mat-chip-option",13),FN(15,"Two fish"),nf(),ya$2(16,"mat-chip-option",14),FN(17,"Accent fish"),nf(),ya$2(18,"mat-chip-option",15),FN(19,"Warn fish"),nf()()(),ya$2(20,"div",16)(21,"pre"),FN(22,"              "),cD(23,"code",17),FN(24,`
            `),nf()(),ya$2(25,"div",18)(26,"pre"),FN(27,"              "),cD(28,"code",19),FN(29,`
            `),nf()()()(),ya$2(30,"div",7)(31,"app-code-view",8)(32,"h4",9),FN(33," Avatar "),nf(),ya$2(34,"div",10)(35,"mat-chip-set",20)(36,"mat-chip",13),cD(37,"img",21),FN(38," Anderson "),nf(),ya$2(39,"mat-chip",12),cD(40,"img",22),FN(41," Monty "),nf(),ya$2(42,"mat-chip",23),cD(43,"img",24),FN(44," Mathew "),nf()()(),ya$2(45,"div",16)(46,"pre"),FN(47,"              "),cD(48,"code",17),FN(49,`
            `),nf()(),ya$2(50,"div",18)(51,"pre"),FN(52,"              "),cD(53,"code",19),FN(54,`
            `),nf()()()(),ya$2(55,"div",7)(56,"app-code-view",8)(57,"h4",9),FN(58," Drag n Drop "),nf(),ya$2(59,"div",10)(60,"mat-chip-set",25),mD("cdkDropListDropped",function(p){return a.drop(p)}),UM(61,oo,2,1,"mat-chip",26,Xi),nf()(),ya$2(63,"div",16)(64,"pre"),FN(65,"              "),cD(66,"code",17),FN(67,`
            `),nf()(),ya$2(68,"div",18)(69,"pre"),FN(70,"              "),cD(71,"code",19),FN(72,`
            `),nf()()()(),ya$2(73,"div",7)(74,"app-code-view",8)(75,"h4",9),FN(76," Stacked "),nf(),ya$2(77,"div",10)(78,"mat-chip-listbox",27),UM(79,ro,2,1,"mat-chip-option",28,HM),nf()(),ya$2(81,"div",16)(82,"pre"),FN(83,"              "),cD(84,"code",17),FN(85,`
            `),nf()(),ya$2(86,"div",18)(87,"pre"),FN(88,"              "),cD(89,"code",19),FN(90,`
            `),nf()()()(),ya$2(91,"div",29)(92,"app-code-view",8)(93,"h4",9),FN(94," Input "),nf(),ya$2(95,"div",10)(96,"mat-form-field",30)(97,"mat-label"),FN(98,"Favorite Fruits"),nf(),ya$2(99,"mat-chip-grid",31,0),UM(101,lo,5,4,"mat-chip-row",32,Xi),ya$2(103,"input",33),mD("matChipInputTokenEnd",function(p){return a.add(p)}),nf()()()(),ya$2(104,"div",16)(105,"pre"),FN(106,"              "),cD(107,"code",17),FN(108,`
            `),nf()(),ya$2(109,"div",18)(110,"pre"),FN(111,"              "),cD(112,"code",19),FN(113,`
            `),nf()()()(),ya$2(114,"div",29)(115,"app-code-view",8)(116,"h4",9),FN(117," Form Control "),nf(),ya$2(118,"div",10)(119,"div",34)(120,"button",35),mD("click",function(){return a.formControl.disable()}),FN(121," Disable form control "),nf(),ya$2(122,"button",36),mD("click",function(){return a.formControl.enable()}),FN(123," Enable form control "),nf()(),ya$2(124,"mat-form-field",37)(125,"mat-label"),FN(126,"Video keywords"),nf(),ya$2(127,"mat-chip-grid",38,1),UM(129,mo,5,1,"mat-chip-row",null,HM),nf(),t_(),ya$2(131,"input",39),mD("matChipInputTokenEnd",function(p){return a.addForm(p)}),nf()(),ya$2(132,"p")(133,"span",40),FN(134,"The following keywords are entered:"),nf(),FN(135),nf()(),ya$2(136,"div",16)(137,"pre"),FN(138,"              "),cD(139,"code",17),FN(140,`
            `),nf()(),ya$2(141,"div",18)(142,"pre"),FN(143,"              "),cD(144,"code",19),FN(145,`
            `),nf()()()()()()()),m&2){let d=dN(100),p=dN(128);sS(7),aD("isTitle",true),sS(16),aD("highlight",a.codeForBasicChips),sS(5),aD("highlightAuto",a.codeForBasicChipsTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForAvatarChips),sS(5),aD("highlightAuto",a.codeForAvatarChipsTs),sS(3),aD("isTitle",true),sS(5),$M(a.vegetables()),sS(5),aD("highlight",a.codeForDragDropChips),sS(5),aD("highlightAuto",a.codeForDragDropChipsTs),sS(3),aD("isTitle",true),sS(5),$M(a.bestBoys),sS(5),aD("highlight",a.codeForStackedChips),sS(5),aD("highlightAuto",a.codeForStackedChipsTs),sS(3),aD("isTitle",true),sS(9),$M(a.fruits),sS(2),aD("matChipInputFor",d)("matChipInputSeparatorKeyCodes",a.separatorKeysCodes)("matChipInputAddOnBlur",a.addOnBlur),sS(4),aD("highlight",a.codeForInputChips),sS(5),aD("highlightAuto",a.codeForInputChipsTs),sS(3),aD("isTitle",true),sS(12),aD("formControl",a.formControl),r_(),sS(2),$M(a.keywords()),sS(2),aD("matChipInputFor",p),sS(4),uf(" ",a.formControl.value," "),sS(4),aD("highlight",a.codeForFormControlChips),sS(5),aD("highlightAuto",a.codeForFormControlChipsTs);}},dependencies:[$t,Oa$1,tr$1,Ut,P,Qt,Kt$1,Wt,vt,mt,Nt,ut,Xi$1,ya$1,ka$1,Ib,Eb,Db,Mb,Ze,We,Vh,Dh,Ph,Tl,Qf,Kf,oe,he,le,_],styles:[".example-box.cdk-drag-animating[_ngcontent-%COMP%], .example-chip[_ngcontent-%COMP%]   .cdk-drop-list-dragging[_ngcontent-%COMP%]{transition:transform .25s cubic-bezier(0,0,.2,1)}"]});}}return l})();var qi=`  <div class="grid grid-cols-12 gap-6">
                <div class="sm:col-span-6 col-span-12">
                  <button mat-flat-button color="primary" (click)="openDialog('0ms', '0ms')" class="w-full">
                    Open Dialog without animation
                  </button>
                </div>
                <div class="sm:col-span-6 col-span-12">
                  <button mat-flat-button color="accent" class="ms-2" (click)="openDialog('3000ms', '1500ms')"
                    class="w-full">
                    Open Dialog slowly
                  </button>
                </div>
              </div>

              <!-- dialog view -->
              <h5 mat-dialog-title class="mat-subtitle-1">Delete file</h5>
              <div mat-dialog-content class="text-sm lh-16">
                Would you like to delete cat.jpeg?
              </div>
              <div mat-dialog-actions class="p-6 pt-0">
                <button mat-flat-button class="bg-error text-white!" mat-dialog-close>
                  No
                </button>
                <button mat-flat-button mat-dialog-close cdkFocusInitial>Ok</button>
              </div>
`,Yi=`  <button mat-flat-button color="primary" (click)="openHeaderDialog()" class="w-full">
                Open Scrollable Dialog
              </button>

               <!-- dialog view -->
               <h2 mat-dialog-title>Install Angular</h2>
              <mat-dialog-content class="mat-typography">
                <h3 class="text-base font-semibold mt-4">Develop across all platforms</h3>
                <p class="text-sm lh-24">
                  Learn one way to build applications with Angular and reuse your code and
                  abilities to build apps for any deployment target. For web, mobile web,
                  native mobile and native desktop.
                </p>

                <h3 class="text-base font-semibold mt-4">Speed &amp; Performance</h3>
                <p class="text-sm lh-24">
                  Achieve the maximum speed possible on the Web Platform today, and take it
                  further, via Web Workers and server-side rendering. Angular puts you in
                  control over scalability. Meet huge data requirements by building data
                  models on RxJS, Immutable.js or another push-model.
                </p>

                <h3 class="text-base font-semibold mt-4">Incredible tooling</h3>
                <p class="text-sm lh-24">
                  Build features quickly with simple, declarative templates. Extend the
                  template language with your own components and use a wide array of existing
                  components. Get immediate Angular-specific help and feedback with nearly
                  every IDE and editor. All this comes together so you can focus on building
                  amazing apps rather than trying to make the code work.
                </p>

                <h3 class="text-base font-semibold mt-4">Loved by millions</h3>
                <p class="text-sm lh-24">
                  From prototype through global deployment, Angular delivers the productivity
                  and scalable infrastructure that supports Google's largest applications.
                </p>

                <h3 class="text-base font-semibold mt-4">What is Angular?</h3>

                <p class="text-sm lh-24">
                  Angular is a platform that makes it easy to build applications with the web.
                  Angular combines declarative templates, dependency injection, end to end
                  tooling, and integrated best practices to solve development challenges.
                  Angular empowers developers to build applications that live on the web,
                  mobile, or the desktop
                </p>

                <h3 class="text-base font-semibold mt-4">Architecture overview</h3>

                <p class="text-sm lh-24">
                  Angular is a platform and framework for building client applications in HTML
                  and TypeScript. Angular is itself written in TypeScript. It implements core
                  and optional functionality as a set of TypeScript libraries that you import
                  into your apps.
                </p>

                <p class="text-sm lh-24">
                  The basic building blocks of an Angular application are NgModules, which
                  provide a compilation context for components. NgModules collect related code
                  into functional sets; an Angular app is defined by a set of NgModules. An
                  app always has at least a root module that enables bootstrapping, and
                  typically has many more feature modules.
                </p>

                <p class="text-sm lh-24">
                  Components define views, which are sets of screen elements that Angular can
                  choose among and modify according to your program logic and data. Every app
                  has at least a root component.
                </p>

                <p class="text-sm lh-24">
                  Components use services, which provide specific functionality not directly
                  related to views. Service providers can be injected into components as
                  dependencies, making your code modular, reusable, and efficient.
                </p>

                <p class="text-sm lh-24">
                  Both components and services are simply classes, with decorators that mark
                  their type and provide metadata that tells Angular how to use them.
                </p>

                <p class="text-sm lh-24">
                  The metadata for a component class associates it with a template that
                  defines a view. A template combines ordinary HTML with Angular directives
                  and binding markup that allow Angular to modify the HTML before rendering it
                  for display.
                </p>

                <p class="text-sm lh-24">
                  The metadata for a service class provides the information Angular needs to
                  make it available to components through Dependency Injection (DI).
                </p>

                <p class="text-sm lh-24">
                  An app's components typically define many views, arranged hierarchically.
                  Angular provides the Router service to help you define navigation paths
                  among views. The router provides sophisticated in-browser navigational
                  capabilities.
                </p>
              </mat-dialog-content>
              <mat-dialog-actions align="end">
                <button mat-flat-button class="bg-error text-white!" mat-dialog-close>Cancel</button>
                <button mat-flat-button [mat-dialog-close]="true" cdkFocusInitial>Install</button>
              </mat-dialog-actions>


`,Ji=`  <button mat-flat-button color="accent" (click)="openInjectDialog()" class="w-full">
                Open dialog
              </button>

              <!-- dialog view -->
              <h1 mat-dialog-title>Favorite Animal</h1>
              <div mat-dialog-content>
                My favorite animal is:
                <ul>
                  <li>
                    @if(data.animal === 'panda') {
                    <span>&#10003;</span>
                    } Panda
                  </li>
                  <li>
                    @if(data.animal === 'unicorn') {
                    <span>&#10003;</span>
                    } Unicorn
                  </li>
                  <li>
                    @if(data.animal === 'lion') {
                    <span>&#10003;</span>
                    } Lion
                  </li>
                </ul>
              </div>

`,Zi=`  <button mat-flat-button class="w-full" color="primary" [matMenuTriggerFor]="menu" #menuTrigger>
                Menu
              </button>
              <mat-menu #menu="matMenu">
                <button mat-menu-item (click)="openMenuDialog()">
                  Open dialog
                </button>
              </mat-menu>

`,$i=`  <mat-form-field appearance="outline" class="w-full">
                <mat-label>What's your name?</mat-label>
                <input matInput [(ngModel)]="name" />
              </mat-form-field>
              <button mat-flat-button class="bg-primary w-full" (click)="openDialogEx()">Pick one</button>
              @if (animal()) {
              <span class="mt-3 block">
                You chose: <span class="font-semibold">{{ animal() }}</span>
              </span>
              }

`;var ea=`  import {Component} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
    import {
      MatDialog,
      MatDialogRef,
      MatDialogActions,
      MatDialogClose,
      MatDialogTitle,
      MatDialogContent,
      MatDialogModule,
    } from '@angular/material/dialog';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-dialog',
        templateUrl: 'dialog.component.html',
        imports: [
          MatButtonModule,
          MatDialogActions,
          MatDialogClose,
          MatDialogTitle,
          MatDialogContent,
          MatDialogModule,
        ],
        changeDetection: ChangeDetectionStrategy.OnPush
    })

    //  1
    @Component({
        selector: 'dialog-overview',
        imports: [MatDialogActions, MatDialogClose, MatDialogTitle, MatDialogContent, MatButtonModule],
        templateUrl: 'dialog-overview.component.html'
    })
    export class AppDialogOverviewComponent {
      constructor(public dialogRef: MatDialogRef<AppDialogOverviewComponent>) {}
    }

    export class AppDialogComponent {
        // 1
          openDialog(
            enterAnimationDuration: string,
            exitAnimationDuration: string
          ): void {
            this.dialog.open(AppDialogOverviewComponent, {
              width: '290px',
              enterAnimationDuration,
              exitAnimationDuration,
            });
          }
    }
`,ta=`  import {Component} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
    import {
      MatDialog,
      MatDialogRef,
      MatDialogActions,
      MatDialogClose,
      MatDialogTitle,
      MatDialogContent,
      MatDialogModule,
    } from '@angular/material/dialog';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-dialog',
        templateUrl: 'dialog.component.html',
        imports: [
          MatButtonModule,
          MatDialogActions,
          MatDialogClose,
          MatDialogTitle,
          MatDialogContent,
          MatDialogModule,
        ],
        changeDetection: ChangeDetectionStrategy.OnPush
    })

    /**
     * @title 2 Dialog with header, scrollable content and actions
     */
    @Component({
        selector: 'dialog-content',
        imports: [MatDialogActions, MatDialogClose, MatDialogTitle, MatDialogContent, MatButtonModule],
        templateUrl: 'dialog-content.component.html'
    })
    export class AppDialogContentComponent {}

    export class AppDialogComponent {
        // 2
          openHeaderDialog() {
            const dialogRef = this.dialog.open(AppDialogContentComponent);
        
            dialogRef.afterClosed().subscribe((result) => {
              console.log('Dialog result: result');
            });
          }
    }
`,ia=`  import {Component} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
    import {
      MatDialog,
      MatDialogRef,
      MatDialogActions,
      MatDialogClose,
      MatDialogTitle,
      MatDialogContent,
      MatDialogModule,
    } from '@angular/material/dialog';

    export interface DialogData {
      animal: 'panda' | 'unicorn' | 'lion';
    }

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-dialog',
        templateUrl: 'dialog.component.html',
        imports: [
          MatButtonModule,
          MatDialogActions,
          MatDialogClose,
          MatDialogTitle,
          MatDialogContent,
          MatDialogModule,
        ],
        changeDetection: ChangeDetectionStrategy.OnPush
    })

    // 3
    @Component({
        selector: 'dialog-data-example-dialog',
        imports: [MatDialogActions, MatDialogClose, MatDialogTitle, MatDialogContent, MatButtonModule],
        templateUrl: 'dialog-data.component.html'
    })
    export class AppDialogDataComponent {
      constructor(@Inject(MAT_DIALOG_DATA) public data: DialogData) {}
    }

    export class AppDialogComponent {
        // 3
          openInjectDialog() {
            this.dialog.open(AppDialogDataComponent, {
              data: {
                animal: 'panda',
              },
            });
          }
    }
`,aa=`  import {Component} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
    import {
      MatDialog,
      MatDialogRef,
      MatDialogActions,
      MatDialogClose,
      MatDialogTitle,
      MatDialogContent,
      MatDialogModule,
    } from '@angular/material/dialog';

    /**
     * @title chips overview
     */
    @Component({
        selector: 'app-dialog',
        templateUrl: 'dialog.component.html',
        imports: [
          MatButtonModule,
          MatDialogActions,
          MatDialogClose,
          MatDialogTitle,
          MatDialogContent,
          MatDialogModule,
        ],
        changeDetection: ChangeDetectionStrategy.OnPush
    })

    // 4
    @Component({
        selector: 'dialog-menu',
        imports: [MatDialogActions, MatDialogClose, MatDialogTitle, MatDialogContent, MatButtonModule],
        templateUrl: 'dialog-menu.component.html'
    })
    export class AppDialogMenuComponent {}

    export class AppDialogComponent {
        // 4
        @ViewChild('menuTrigger') menuTrigger: MatMenuTrigger;
      
        constructor(public dialog: MatDialog) {}

        openMenuDialog() {
            const dialogRef = this.dialog.open(AppDialogMenuComponent, {
              restoreFocus: false,
            });
        
            // Manually restore focus to the menu trigger since the element that
            // opens the dialog won't be in the DOM any more when the dialog closes.
            dialogRef.afterClosed().subscribe(() => this.menuTrigger.focus());
        }
    }
`,na=`  import {Component} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
    import {
      MatDialog,
      MatDialogRef,
      MatDialogActions,
      MatDialogClose,
      MatDialogTitle,
      MatDialogContent,
      MatDialogModule,
    } from '@angular/material/dialog';

    @Component({
        selector: 'dialog-form-overview',
        templateUrl: 'dialog-form-overview.component.html',
        imports: [
            MatFormFieldModule,
            MatInputModule,
            FormsModule,
            MatButtonModule,
            MatDialogTitle,
            MatDialogContent,
            MatDialogActions,
            MatDialogClose,
        ],
        changeDetection: ChangeDetectionStrategy.OnPush
    })
    export class DialogOverviewExampleDialog {
      readonly dialogRef = inject(MatDialogRef<DialogOverviewExampleDialog>);
      readonly data = inject<DialogData2>(MAT_DIALOG_DATA);
      readonly animal = model(this.data.animal);
    
      onNoClick(): void {
        this.dialogRef.close();
      }
    }

    // 5

    export interface DialogData2 {
      animal: any;
      name: string;
    }

    export class AppDialogComponent {
        // 5
          readonly animal = signal('');
          readonly name = model('');
          readonly dialogEx = inject(MatDialog);
        
          openDialogEx(): void {
            const dialogRef = this.dialogEx.open(DialogOverviewExampleDialog, {
              data: {name: this.name(), animal: this.animal()},
            });
        
            dialogRef.afterClosed().subscribe(result => {
              console.log('The dialog was closed');
              if (result !== undefined) {
                this.animal.set(result);
              }
            });
          }
    }
`;function po(l,c){l&1&&(ya$2(0,"span"),FN(1,"\u2713"),nf());}function co(l,c){l&1&&(ya$2(0,"span"),FN(1,"\u2713"),nf());}function uo(l,c){l&1&&(ya$2(0,"span"),FN(1,"\u2713"),nf());}var go=["menuTrigger"];function ho(l,c){if(l&1&&(ya$2(0,"span",24),FN(1," You chose: "),ya$2(2,"span",25),FN(3),nf()()),l&2){let s=rN();sS(3),VD(s.animal());}}var bo=(()=>{class l{constructor(s){this.dialogRef=s;}static{this.\u0275fac=function(m){return new(m||l)(W(ti))};}static{this.\u0275cmp=$_({type:l,selectors:[["dialog-overview"]],decls:9,vars:0,consts:[["mat-dialog-title","",1,"mat-subtitle-1"],["mat-dialog-content","",1,"text-sm","lh-16"],["mat-dialog-actions","",1,"p-6","pt-0"],["mat-flat-button","","mat-dialog-close","",1,"bg-error","text-white!"],["mat-flat-button","","mat-dialog-close","","cdkFocusInitial",""]],template:function(m,a){m&1&&(ya$2(0,"h5",0),FN(1,"Delete file"),nf(),ya$2(2,"div",1),FN(3,` Would you like to delete cat.jpeg?
`),nf(),ya$2(4,"div",2)(5,"button",3),FN(6," No "),nf(),ya$2(7,"button",4),FN(8,"Ok"),nf()());},dependencies:[r_$1,i_,n_,a_,Qf,Kf],encapsulation:2});}}return l})(),So=(()=>{class l{static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["dialog-content"]],decls:46,vars:1,consts:[["mat-dialog-title",""],[1,"mat-typography"],[1,"text-base","font-semibold","mt-4"],[1,"text-sm","lh-24"],["align","end"],["mat-flat-button","","mat-dialog-close","",1,"bg-error","text-white!"],["mat-flat-button","","cdkFocusInitial","",3,"mat-dialog-close"]],template:function(m,a){m&1&&(ya$2(0,"h2",0),FN(1,"Install Angular"),nf(),ya$2(2,"mat-dialog-content",1)(3,"h3",2),FN(4,"Develop across all platforms"),nf(),ya$2(5,"p",3),FN(6," Learn one way to build applications with Angular and reuse your code and abilities to build apps for any deployment target. For web, mobile web, native mobile and native desktop. "),nf(),ya$2(7,"h3",2),FN(8,"Speed & Performance"),nf(),ya$2(9,"p",3),FN(10," Achieve the maximum speed possible on the Web Platform today, and take it further, via Web Workers and server-side rendering. Angular puts you in control over scalability. Meet huge data requirements by building data models on RxJS, Immutable.js or another push-model. "),nf(),ya$2(11,"h3",2),FN(12,"Incredible tooling"),nf(),ya$2(13,"p",3),FN(14," Build features quickly with simple, declarative templates. Extend the template language with your own components and use a wide array of existing components. Get immediate Angular-specific help and feedback with nearly every IDE and editor. All this comes together so you can focus on building amazing apps rather than trying to make the code work. "),nf(),ya$2(15,"h3",2),FN(16,"Loved by millions"),nf(),ya$2(17,"p",3),FN(18," From prototype through global deployment, Angular delivers the productivity and scalable infrastructure that supports Google's largest applications. "),nf(),ya$2(19,"h3",2),FN(20,"What is Angular?"),nf(),ya$2(21,"p",3),FN(22," Angular is a platform that makes it easy to build applications with the web. Angular combines declarative templates, dependency injection, end to end tooling, and integrated best practices to solve development challenges. Angular empowers developers to build applications that live on the web, mobile, or the desktop "),nf(),ya$2(23,"h3",2),FN(24,"Architecture overview"),nf(),ya$2(25,"p",3),FN(26," Angular is a platform and framework for building client applications in HTML and TypeScript. Angular is itself written in TypeScript. It implements core and optional functionality as a set of TypeScript libraries that you import into your apps. "),nf(),ya$2(27,"p",3),FN(28," The basic building blocks of an Angular application are NgModules, which provide a compilation context for components. NgModules collect related code into functional sets; an Angular app is defined by a set of NgModules. An app always has at least a root module that enables bootstrapping, and typically has many more feature modules. "),nf(),ya$2(29,"p",3),FN(30," Components define views, which are sets of screen elements that Angular can choose among and modify according to your program logic and data. Every app has at least a root component. "),nf(),ya$2(31,"p",3),FN(32," Components use services, which provide specific functionality not directly related to views. Service providers can be injected into components as dependencies, making your code modular, reusable, and efficient. "),nf(),ya$2(33,"p",3),FN(34," Both components and services are simply classes, with decorators that mark their type and provide metadata that tells Angular how to use them. "),nf(),ya$2(35,"p",3),FN(36," The metadata for a component class associates it with a template that defines a view. A template combines ordinary HTML with Angular directives and binding markup that allow Angular to modify the HTML before rendering it for display. "),nf(),ya$2(37,"p",3),FN(38," The metadata for a service class provides the information Angular needs to make it available to components through Dependency Injection (DI). "),nf(),ya$2(39,"p",3),FN(40," An app's components typically define many views, arranged hierarchically. Angular provides the Router service to help you define navigation paths among views. The router provides sophisticated in-browser navigational capabilities. "),nf()(),ya$2(41,"mat-dialog-actions",4)(42,"button",5),FN(43,"Cancel"),nf(),ya$2(44,"button",6),FN(45,"Install"),nf()()),m&2&&(sS(44),aD("mat-dialog-close",true));},dependencies:[r_$1,i_,n_,a_,Qf,Kf],encapsulation:2});}}return l})(),fo=(()=>{class l{constructor(s){this.data=s;}static{this.\u0275fac=function(m){return new(m||l)(W(Pl))};}static{this.\u0275cmp=$_({type:l,selectors:[["dialog-data-example-dialog"]],decls:14,vars:3,consts:[["mat-dialog-title",""],["mat-dialog-content",""]],template:function(m,a){m&1&&(ya$2(0,"h1",0),FN(1,"Favorite Animal"),nf(),ya$2(2,"div",1),FN(3," My favorite animal is: "),ya$2(4,"ul")(5,"li"),jM(6,po,2,0,"span"),FN(7," Panda "),nf(),ya$2(8,"li"),jM(9,co,2,0,"span"),FN(10," Unicorn "),nf(),ya$2(11,"li"),jM(12,uo,2,0,"span"),FN(13," Lion "),nf()()()),m&2&&(sS(6),BM(a.data.animal==="panda"?6:-1),sS(3),BM(a.data.animal==="unicorn"?9:-1),sS(3),BM(a.data.animal==="lion"?12:-1));},dependencies:[n_,a_,Qf],encapsulation:2});}}return l})(),vo=(()=>{class l{static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["dialog-menu"]],decls:5,vars:0,consts:[[1,"text-sm"],["mat-flat-button","","mat-dialog-close",""]],template:function(m,a){m&1&&(ya$2(0,"mat-dialog-content",0),FN(1," This is a dialog "),nf(),ya$2(2,"mat-dialog-actions")(3,"button",1),FN(4,"Okay"),nf()());},dependencies:[r_$1,i_,a_,Qf,Kf],encapsulation:2});}}return l})(),To=(()=>{class l{constructor(){this.dialogRef=g(ti),this.data=g(Pl),this.animal=D3(this.data.animal);}onNoClick(){this.dialogRef.close();}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["dialog-form-overview"]],inputs:{animal:[1,"animal"]},outputs:{animal:"animalChange"},decls:14,vars:3,consts:[["mat-dialog-title",""],["appearance","outline",1,"w-full"],["matInput","",3,"ngModelChange","ngModel"],["mat-flat-button","",1,"bg-error","text-white!",3,"click"],["mat-flat-button","","cdkFocusInitial","",3,"mat-dialog-close"]],template:function(m,a){m&1&&(ya$2(0,"h2",0),FN(1),nf(),ya$2(2,"mat-dialog-content")(3,"p"),FN(4,"What's your favorite animal?"),nf(),ya$2(5,"mat-form-field",1)(6,"mat-label"),FN(7,"Favorite Animal"),nf(),ya$2(8,"input",2),GD("ngModelChange",function(p){return jN(a.animal,p)||(a.animal=p),p}),nf(),t_(),nf()(),ya$2(9,"mat-dialog-actions")(10,"button",3),mD("click",function(){return a.onNoClick()}),FN(11," No Thanks "),nf(),ya$2(12,"button",4),FN(13," Ok "),nf()()),m&2&&(sS(),uf("Hi ",a.data.name),sS(7),$D("ngModel",a.animal),r_(),sS(4),aD("mat-dialog-close",a.animal()));},dependencies:[$t,Oa$1,tr$1,eg,Jp,Vh,jo$1,Dh,Al,Qf,Kf,n_,a_,r_$1,i_],encapsulation:2});}}return l})(),oa=(()=>{class l{constructor(s){this.dialog=s,this.codeFordialogAnimations=qi,this.codeFordialogAnimationsTs=ea,this.codeForScrollable=Yi,this.codeForScrollableTs=ta,this.codeForInjecting=Ji,this.codeForInjectingTs=ia,this.codeForMenu=Zi,this.codeForMenuTs=aa,this.codeForOverview=$i,this.codeForOverviewTs=na,this.animal=Po$1(""),this.name=D3(""),this.dialogEx=g(xn$1);}openDialogEx(){this.dialogEx.open(To,{data:{name:this.name(),animal:this.animal()}}).afterClosed().subscribe(m=>{console.log("The dialog was closed"),m!==void 0&&this.animal.set(m);});}openDialog(s,m){this.dialog.open(bo,{width:"290px",enterAnimationDuration:s,exitAnimationDuration:m});}openHeaderDialog(){this.dialog.open(So).afterClosed().subscribe(m=>{console.log(`Dialog result: ${m}`);});}openInjectDialog(){this.dialog.open(fo,{data:{animal:"panda"}});}openMenuDialog(){this.dialog.open(vo,{restoreFocus:false}).afterClosed().subscribe(()=>this.menuTrigger.focus());}static{this.\u0275fac=function(m){return new(m||l)(W(xn$1))};}static{this.\u0275cmp=$_({type:l,selectors:[["app-dialog"]],viewQuery:function(m,a){if(m&1&&ED(go,5),m&2){let d;cN(d=uN())&&(a.menuTrigger=d.first);}},inputs:{name:[1,"name"]},outputs:{name:"nameChange"},decls:106,vars:18,consts:[["menuTrigger",""],["menu","matMenu"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"sm:col-span-6","col-span-12"],["mat-flat-button","","color","primary",1,"w-full",3,"click"],["mat-flat-button","","color","accent",1,"w-full",3,"click"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"col-span-12","lg:col-span-6"],["mat-flat-button","","color","primary",1,"w-full",3,"matMenuTriggerFor"],["mat-menu-item","",3,"click"],["appearance","outline",1,"w-full"],["matInput","",3,"ngModelChange","ngModel"],["mat-flat-button","",1,"bg-primary","w-full",3,"click"],[1,"mt-3","block"],[1,"font-semibold"]],template:function(m,a){if(m&1){let d=QM();ya$2(0,"mat-card",2)(1,"div",3)(2,"mat-card-title",4),FN(3,"Dialog"),nf()(),ya$2(4,"mat-card-content",5)(5,"div",6)(6,"div",7)(7,"app-code-view",8)(8,"h4",9),FN(9," Animations "),nf(),ya$2(10,"div",10)(11,"div",6)(12,"div",11)(13,"button",12),mD("click",function(){return a.openDialog("0ms","0ms")}),FN(14," Open Dialog without animation "),nf()(),ya$2(15,"div",11)(16,"button",13),mD("click",function(){return a.openDialog("3000ms","1500ms")}),FN(17," Open Dialog slowly "),nf()()()(),ya$2(18,"div",14)(19,"pre"),FN(20,"              "),cD(21,"code",15),FN(22,`
            `),nf()(),ya$2(23,"div",16)(24,"pre"),FN(25,"              "),cD(26,"code",17),FN(27,`
            `),nf()()()(),ya$2(28,"div",18)(29,"app-code-view",8)(30,"h4",9),FN(31," Scrollable content and actions "),nf(),ya$2(32,"div",10)(33,"button",12),mD("click",function(){return a.openHeaderDialog()}),FN(34," Open Scrollable Dialog "),nf()(),ya$2(35,"div",14)(36,"pre"),FN(37,"              "),cD(38,"code",15),FN(39,`
            `),nf()(),ya$2(40,"div",16)(41,"pre"),FN(42,"              "),cD(43,"code",17),FN(44,`
            `),nf()()()(),ya$2(45,"div",18)(46,"app-code-view",8)(47,"h4",9),FN(48," Injecting data on Open "),nf(),ya$2(49,"div",10)(50,"button",13),mD("click",function(){return a.openInjectDialog()}),FN(51," Open dialog "),nf()(),ya$2(52,"div",14)(53,"pre"),FN(54,"              "),cD(55,"code",15),FN(56,`
            `),nf()(),ya$2(57,"div",16)(58,"pre"),FN(59,"              "),cD(60,"code",17),FN(61,`
            `),nf()()()(),ya$2(62,"div",18)(63,"app-code-view",8)(64,"h4",9),FN(65," Dialog launched from a menu "),nf(),ya$2(66,"div",10)(67,"button",19,0),FN(69," Menu "),nf(),ya$2(70,"mat-menu",null,1)(72,"button",20),mD("click",function(){return a.openMenuDialog()}),FN(73," Open dialog "),nf()()(),ya$2(74,"div",14)(75,"pre"),FN(76,"              "),cD(77,"code",15),FN(78,`
            `),nf()(),ya$2(79,"div",16)(80,"pre"),FN(81,"              "),cD(82,"code",17),FN(83,`
            `),nf()()()(),ya$2(84,"div",18)(85,"app-code-view",8)(86,"h4",9),FN(87," Dialog Overview "),nf(),ya$2(88,"div",10)(89,"mat-form-field",21)(90,"mat-label"),FN(91,"What's your name?"),nf(),ya$2(92,"input",22),GD("ngModelChange",function(x){return kh(d),jN(a.name,x)||(a.name=x),Ph$1(x)}),nf(),t_(),nf(),ya$2(93,"button",23),mD("click",function(){return a.openDialogEx()}),FN(94,"Pick one"),nf(),jM(95,ho,4,1,"span",24),nf(),ya$2(96,"div",14)(97,"pre"),FN(98,"              "),cD(99,"code",15),FN(100,`
            `),nf()(),ya$2(101,"div",16)(102,"pre"),FN(103,"              "),cD(104,"code",17),FN(105,`
            `),nf()()()()()()();}if(m&2){let d=dN(71);sS(7),aD("isTitle",true),sS(14),aD("highlight",a.codeFordialogAnimations),sS(5),aD("highlightAuto",a.codeFordialogAnimationsTs),sS(3),aD("isTitle",true),sS(9),aD("highlight",a.codeForScrollable),sS(5),aD("highlightAuto",a.codeForScrollableTs),sS(3),aD("isTitle",true),sS(9),aD("highlight",a.codeForInjecting),sS(5),aD("highlightAuto",a.codeForInjectingTs),sS(3),aD("isTitle",true),sS(4),aD("matMenuTriggerFor",d),sS(10),aD("highlight",a.codeForMenu),sS(5),aD("highlightAuto",a.codeForMenuTs),sS(3),aD("isTitle",true),sS(7),$D("ngModel",a.name),r_(),sS(3),BM(a.animal()?95:-1),sS(4),aD("highlight",a.codeForOverview),sS(5),aD("highlightAuto",a.codeForOverviewTs);}},dependencies:[Qf,Kf,Xa$1,Si,rn$1,sm,Ib,Eb,Db,Mb,Tr,$t,Oa$1,tr$1,eg,Jp,Vh,jo$1,Dh,Al,oe,he,le,_],encapsulation:2});}}return l})();var ra=`  <mat-list>
              <mat-list-item>Item 1</mat-list-item>
              <mat-divider></mat-divider>
              <mat-list-item>Item 2</mat-list-item>
              <mat-divider></mat-divider>
              <mat-list-item>Item 3</mat-list-item>
            </mat-list>
`,la=`  <mat-list>
                <mat-list-item>Home</mat-list-item>
                <mat-divider [inset]="true"></mat-divider>
                <mat-list-item>UI</mat-list-item>
                <mat-divider [inset]="true"></mat-divider>
                <mat-list-item>Forms</mat-list-item>
              </mat-list>
`,ma=`  <mat-list class="flex">
              <mat-list-item>Home</mat-list-item>
              <mat-divider [vertical]="true"></mat-divider>
              <mat-list-item>UI</mat-list-item>
              <mat-divider [vertical]="true"></mat-divider>
              <mat-list-item>Forms</mat-list-item>
            </mat-list>
`;var tt=`  import {Component} from '@angular/core';
    import {MatDividerModule} from '@angular/material/divider';
    import { MatListModule } from '@angular/material/list';

    /**
     * @title Divider overview
     */
    @Component({
        selector: 'app-divider',
        imports: [MatDividerModule, MatListModule, MatCardModule],
        templateUrl: './divider.component.html'
    })
    export class AppDividerComponent {
        
    }
`;var sa=(()=>{class l{constructor(){this.codeForDividerBasic=ra,this.codeForDividerBasicTs=tt,this.codeForDividerInset=la,this.codeForDividerInsetTs=tt,this.codeForDividerVertical=ma,this.codeForDividerVerticalTs=tt;}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-divider"]],decls:78,vars:13,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[3,"inset"],[1,"flex"],[3,"vertical"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Divider"),nf()(),ya$2(4,"mat-card-content",3)(5,"div",4)(6,"div",5)(7,"app-code-view",6)(8,"h4",7),FN(9," Basic "),nf(),ya$2(10,"div",8)(11,"mat-list")(12,"mat-list-item"),FN(13,"Item 1"),nf(),cD(14,"mat-divider"),ya$2(15,"mat-list-item"),FN(16,"Item 2"),nf(),cD(17,"mat-divider"),ya$2(18,"mat-list-item"),FN(19,"Item 3"),nf()()(),ya$2(20,"div",9)(21,"pre"),FN(22,"              "),cD(23,"code",10),FN(24,`
            `),nf()(),ya$2(25,"div",11)(26,"pre"),FN(27,"              "),cD(28,"code",12),FN(29,`
            `),nf()()()(),ya$2(30,"div",5)(31,"app-code-view",6)(32,"h4",7),FN(33," Inset "),nf(),ya$2(34,"div",8)(35,"mat-list")(36,"mat-list-item"),FN(37,"Home"),nf(),cD(38,"mat-divider",13),ya$2(39,"mat-list-item"),FN(40,"UI"),nf(),cD(41,"mat-divider",13),ya$2(42,"mat-list-item"),FN(43,"Forms"),nf()()(),ya$2(44,"div",9)(45,"pre"),FN(46,"              "),cD(47,"code",10),FN(48,`
            `),nf()(),ya$2(49,"div",11)(50,"pre"),FN(51,"              "),cD(52,"code",12),FN(53,`
            `),nf()()()(),ya$2(54,"div",5)(55,"app-code-view",6)(56,"h4",7),FN(57," Vertical "),nf(),ya$2(58,"div",8)(59,"mat-list",14)(60,"mat-list-item"),FN(61,"Home"),nf(),cD(62,"mat-divider",15),ya$2(63,"mat-list-item"),FN(64,"UI"),nf(),cD(65,"mat-divider",15),ya$2(66,"mat-list-item"),FN(67,"Forms"),nf()()(),ya$2(68,"div",9)(69,"pre"),FN(70,"              "),cD(71,"code",10),FN(72,`
            `),nf()(),ya$2(73,"div",11)(74,"pre"),FN(75,"              "),cD(76,"code",12),FN(77,`
            `),nf()()()()()()()),m&2&&(sS(7),aD("isTitle",true),sS(16),aD("highlight",a.codeForDividerBasic),sS(5),aD("highlightAuto",a.codeForDividerBasicTs),sS(3),aD("isTitle",true),sS(7),aD("inset",true),sS(3),aD("inset",true),sS(6),aD("highlight",a.codeForDividerInset),sS(5),aD("highlightAuto",a.codeForDividerInsetTs),sS(3),aD("isTitle",true),sS(7),aD("vertical",true),sS(3),aD("vertical",true),sS(6),aD("highlight",a.codeForDividerVertical),sS(5),aD("highlightAuto",a.codeForDividerVerticalTs));},dependencies:[Jn$1,Yn$1,sr$1,uh,_h,Ib,Eb,Db,Mb,oe,he,le,_],encapsulation:2});}}return l})();var pa=`  import {Component} from '@angular/core';
    import { MatExpansionModule } from '@angular/material/expansion';

    /**
     * @title Expansion overview
     */
    @Component({
        selector: 'app-expansion',
            providers: [provideNativeDateAdapter()],
            imports: [
                MatExpansionModule,
            ],
            changeDetection: ChangeDetectionStrategy.OnPush,
            templateUrl: './expansion.component.html'
    })
    export class AppExpansionComponent {
        // basic
        panelOpenState = false;
    }
`,da=`  import {Component} from '@angular/core';
    import { MatExpansionModule } from '@angular/material/expansion';

    /**
     * @title Expansion overview
     */
    @Component({
        selector: 'app-expansion',
            providers: [provideNativeDateAdapter()],
            imports: [
                MatExpansionModule,
            ],
            changeDetection: ChangeDetectionStrategy.OnPush,
            templateUrl: './expansion.component.html'
    })
    export class AppExpansionComponent {
        // expand all
        @ViewChild(MatAccordion) accordion: MatAccordion;
        constructor() {}
    }
`,ca=`  import {Component} from '@angular/core';
    import { MatExpansionModule } from '@angular/material/expansion';

    /**
     * @title Expansion overview
     */
    @Component({
        selector: 'app-expansion',
            providers: [provideNativeDateAdapter()],
            imports: [
                MatExpansionModule,
            ],
            changeDetection: ChangeDetectionStrategy.OnPush,
            templateUrl: './expansion.component.html'
    })
    export class AppExpansionComponent {
        // accordian
        step = 0;

        setStep(index: number) {
            this.step = index;
        }

        nextStep() {
            this.step++;
        }

        prevStep() {
            this.step--;
        }
    }
`;var ua=`  <mat-accordion>
            <mat-expansion-panel hideToggle class="cardWithShadow">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold text-sm">
                  This is the expansion title
                </mat-panel-title>
                <mat-panel-description class="text-sm">
                  This is a summary of the content
                </mat-panel-description>
              </mat-expansion-panel-header>
              <p>This is the primary content of the panel.</p>
            </mat-expansion-panel>
            <mat-expansion-panel class="cardWithShadow" (opened)="panelOpenState = true"
              (closed)="panelOpenState = false">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold text-sm">
                  Self aware panel
                </mat-panel-title>
                <mat-panel-description class="text-sm">
                  Currently I am {{panelOpenState ? 'open' : 'closed'}}
                </mat-panel-description>
              </mat-expansion-panel-header>
              <p>I'm visible because I am open</p>
            </mat-expansion-panel>
          </mat-accordion>
`,ga=`  <div class="flex items-center mb-4">
            <button mat-flat-button color="primary" (click)="accordion.openAll()">
              Expand All
            </button>
            <button mat-stroked-button color="primary" (click)="accordion.closeAll()" class="ms-2">
              Collapse All
            </button>
          </div>
          <mat-accordion multi>
            <!-- step 1 -->
            <mat-expansion-panel class="cardWithShadow">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold"> Personal data </mat-panel-title>
                <mat-panel-description class="text-sm">
                  Type your name and age
                  <mat-icon class="ml-auto me-2">
                    <i-tabler name="user-circle" class="size-5!"></i-tabler>
                  </mat-icon>
                </mat-panel-description>
              </mat-expansion-panel-header>
  
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 sm:col-span-6">
                  <mat-form-field appearance="outline" color="primary" class="w-full hide-hint">
                    <mat-label>First name</mat-label>
                    <input matInput />
                  </mat-form-field>
                </div>
                <div class="col-span-12 sm:col-span-6">
                  <mat-form-field appearance="outline" color="primary" class="w-full hide-hint">
                    <mat-label>Age</mat-label>
                    <input matInput type="number" min="1" />
                  </mat-form-field>
                </div>
              </div>
            </mat-expansion-panel>
  
            <!-- step 2 -->
            <mat-expansion-panel disabled class="cardWithShadow">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold"> Destination </mat-panel-title>
                <mat-panel-description class="text-sm">
                  Type the country name
                  <mat-icon class="ml-auto me-2">
                    <i-tabler name="current-location" class="size-5!"></i-tabler>
                  </mat-icon>
                </mat-panel-description>
              </mat-expansion-panel-header>
  
              <mat-form-field appearance="outline" color="primary">
                <mat-label>Country</mat-label>
                <input matInput />
              </mat-form-field>
            </mat-expansion-panel>
  
            <!-- step 3 -->
            <mat-expansion-panel class="cardWithShadow">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold">
                  Day of the trip
                </mat-panel-title>
                <mat-panel-description class="text-sm">
                  Inform the date you wish to travel
                  <mat-icon class="ml-auto me-2">
                    <i-tabler name="calendar-due" class="size-5!"></i-tabler>
                  </mat-icon>
                </mat-panel-description>
              </mat-expansion-panel-header>
  
              <div class="grid grid-cols-12 gap-6">
                <div class="col-span-12 sm:col-span-6">
                  <mat-form-field appearance="outline" color="primary" class="w-full hide-hint">
                    <mat-label>Date of Trip</mat-label>
                    <input matInput />
                  </mat-form-field>
                </div>
              </div>
            </mat-expansion-panel>
          </mat-accordion>
`,ha=`  <mat-accordion>
            <mat-expansion-panel hideToggle class="cardWithShadow">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold text-sm">
                  This is the expansion title
                </mat-panel-title>
                <mat-panel-description class="text-sm">
                  This is a summary of the content
                </mat-panel-description>
              </mat-expansion-panel-header>
              <p>This is the primary content of the panel.</p>
            </mat-expansion-panel>
            <mat-expansion-panel class="cardWithShadow" (opened)="panelOpenState = true"
              (closed)="panelOpenState = false">
              <mat-expansion-panel-header>
                <mat-panel-title class="font-semibold text-sm">
                  Self aware panel
                </mat-panel-title>
                <mat-panel-description class="text-sm">
                  Currently I am {{panelOpenState ? 'open' : 'closed'}}
                </mat-panel-description>
              </mat-expansion-panel-header>
              <p>I'm visible because I am open</p>
            </mat-expansion-panel>
          </mat-accordion>
`;var ba=(()=>{class l{constructor(){this.panelOpenState=false,this.step=0,this.codeForBasicExpansion=ua,this.codeForBasicExpansionTs=pa,this.codeForExpandExpansion=ga,this.codeForExpandExpansionTs=da,this.codeForAccordianExpansion=ha,this.codeForAccordianExpansionTs=ca;}setStep(s){this.step=s;}nextStep(){this.step++;}prevStep(){this.step--;}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-expansion"]],viewQuery:function(m,a){if(m&1&&ED(Vn$1,5),m&2){let d;cN(d=uN())&&(a.accordion=d.first);}},features:[qN([Sl()])],decls:174,vars:13,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["hideToggle","",1,"cardWithShadow"],[1,"font-semibold","text-sm"],[1,"text-sm"],[1,"cardWithShadow",3,"opened","closed"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"flex","items-center","mb-4"],["mat-flat-button","","color","primary",3,"click"],["mat-stroked-button","","color","primary",1,"ms-2",3,"click"],["multi",""],[1,"cardWithShadow"],[1,"font-semibold"],[1,"ml-auto","me-2"],["name","user-circle",1,"size-5!"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","sm:col-span-6"],["appearance","outline","color","primary",1,"w-full","hide-hint"],["matInput",""],["matInput","","type","number","min","1"],["disabled","",1,"cardWithShadow"],["name","current-location",1,"size-5!"],["appearance","outline","color","primary"],["name","calendar-due",1,"size-5!"],["hideToggle","",1,"cardWithShadow",3,"opened","expanded"],["mat-flat-button","","color","warn",3,"click"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Expansion Panel"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya$2(8,"div",6)(9,"mat-accordion")(10,"mat-expansion-panel",7)(11,"mat-expansion-panel-header")(12,"mat-panel-title",8),FN(13," This is the expansion title "),nf(),ya$2(14,"mat-panel-description",9),FN(15," This is a summary of the content "),nf()(),ya$2(16,"p"),FN(17,"This is the primary content of the panel."),nf()(),ya$2(18,"mat-expansion-panel",10),mD("opened",function(){return a.panelOpenState=true})("closed",function(){return a.panelOpenState=false}),ya$2(19,"mat-expansion-panel-header")(20,"mat-panel-title",8),FN(21," Self aware panel "),nf(),ya$2(22,"mat-panel-description",9),FN(23),nf()(),ya$2(24,"p"),FN(25,"I'm visible because I am open"),nf()()()(),ya$2(26,"div",11)(27,"pre"),FN(28,"          "),cD(29,"code",12),FN(30,`
        `),nf()(),ya$2(31,"div",13)(32,"pre"),FN(33,"          "),cD(34,"code",14),FN(35,`
        `),nf()()(),ya$2(36,"app-code-view",4)(37,"h4",5),FN(38," Expand/collapse all toggles "),nf(),ya$2(39,"div",6)(40,"div",15)(41,"button",16),mD("click",function(){return a.accordion.openAll()}),FN(42," Expand All "),nf(),ya$2(43,"button",17),mD("click",function(){return a.accordion.closeAll()}),FN(44," Collapse All "),nf()(),ya$2(45,"mat-accordion",18)(46,"mat-expansion-panel",19)(47,"mat-expansion-panel-header")(48,"mat-panel-title",20),FN(49," Personal data "),nf(),ya$2(50,"mat-panel-description",9),FN(51," Type your name and age "),ya$2(52,"mat-icon",21),cD(53,"i-tabler",22),nf()()(),ya$2(54,"div",23)(55,"div",24)(56,"mat-form-field",25)(57,"mat-label"),FN(58,"First name"),nf(),cD(59,"input",26),nf()(),ya$2(60,"div",24)(61,"mat-form-field",25)(62,"mat-label"),FN(63,"Age"),nf(),cD(64,"input",27),nf()()()(),ya$2(65,"mat-expansion-panel",28)(66,"mat-expansion-panel-header")(67,"mat-panel-title",20),FN(68," Destination "),nf(),ya$2(69,"mat-panel-description",9),FN(70," Type the country name "),ya$2(71,"mat-icon",21),cD(72,"i-tabler",29),nf()()(),ya$2(73,"mat-form-field",30)(74,"mat-label"),FN(75,"Country"),nf(),cD(76,"input",26),nf()(),ya$2(77,"mat-expansion-panel",19)(78,"mat-expansion-panel-header")(79,"mat-panel-title",20),FN(80," Day of the trip "),nf(),ya$2(81,"mat-panel-description",9),FN(82," Inform the date you wish to travel "),ya$2(83,"mat-icon",21),cD(84,"i-tabler",31),nf()()(),ya$2(85,"div",23)(86,"div",24)(87,"mat-form-field",25)(88,"mat-label"),FN(89,"Date of Trip"),nf(),cD(90,"input",26),nf()()()()()(),ya$2(91,"div",11)(92,"pre"),FN(93,"          "),cD(94,"code",12),FN(95,`
        `),nf()(),ya$2(96,"div",13)(97,"pre"),FN(98,"          "),cD(99,"code",14),FN(100,`
        `),nf()()(),ya$2(101,"app-code-view",4)(102,"h4",5),FN(103," Accordian "),nf(),ya$2(104,"div",6)(105,"mat-accordion")(106,"mat-expansion-panel",32),mD("opened",function(){return a.setStep(0)}),ya$2(107,"mat-expansion-panel-header")(108,"mat-panel-title",20),FN(109," Personal data "),nf(),ya$2(110,"mat-panel-description",9),FN(111," Type your name and age "),ya$2(112,"mat-icon",21),cD(113,"i-tabler",22),nf()()(),ya$2(114,"div",23)(115,"div",24)(116,"mat-form-field",25)(117,"mat-label"),FN(118,"First name"),nf(),cD(119,"input",26),nf()(),ya$2(120,"div",24)(121,"mat-form-field",25)(122,"mat-label"),FN(123,"Age"),nf(),cD(124,"input",27),nf()()(),ya$2(125,"mat-action-row")(126,"button",16),mD("click",function(){return a.nextStep()}),FN(127," Next "),nf()()(),ya$2(128,"mat-expansion-panel",32),mD("opened",function(){return a.setStep(1)}),ya$2(129,"mat-expansion-panel-header")(130,"mat-panel-title",20),FN(131," Destination "),nf(),ya$2(132,"mat-panel-description",9),FN(133," Type the country name "),ya$2(134,"mat-icon",21),cD(135,"i-tabler",29),nf()()(),ya$2(136,"mat-form-field",25)(137,"mat-label"),FN(138,"Country"),nf(),cD(139,"input",26),nf(),ya$2(140,"mat-action-row")(141,"button",33),mD("click",function(){return a.prevStep()}),FN(142," Previous "),nf(),ya$2(143,"button",16),mD("click",function(){return a.nextStep()}),FN(144," Next "),nf()()(),ya$2(145,"mat-expansion-panel",32),mD("opened",function(){return a.setStep(2)}),ya$2(146,"mat-expansion-panel-header")(147,"mat-panel-title",20),FN(148," Day of the trip "),nf(),ya$2(149,"mat-panel-description",9),FN(150," Inform the date you wish to travel "),ya$2(151,"mat-icon",21),cD(152,"i-tabler",31),nf()()(),ya$2(153,"div",23)(154,"div",24)(155,"mat-form-field",25)(156,"mat-label"),FN(157,"Date of Trip"),nf(),cD(158,"input",26),nf()()(),ya$2(159,"mat-action-row")(160,"button",33),mD("click",function(){return a.prevStep()}),FN(161," Previous "),nf(),ya$2(162,"button",16),mD("click",function(){return a.nextStep()}),FN(163," End "),nf()()()()(),ya$2(164,"div",11)(165,"pre"),FN(166,"          "),cD(167,"code",12),FN(168,`
        `),nf()(),ya$2(169,"div",13)(170,"pre"),FN(171,"          "),cD(172,"code",14),FN(173,`
        `),nf()()()()()),m&2&&(sS(5),aD("isTitle",true),sS(18),uf(" Currently I am ",a.panelOpenState?"open":"closed"," "),sS(6),aD("highlight",a.codeForBasicExpansion),sS(5),aD("highlightAuto",a.codeForBasicExpansionTs),sS(2),aD("isTitle",true),sS(58),aD("highlight",a.codeForExpandExpansion),sS(5),aD("highlightAuto",a.codeForExpandExpansionTs),sS(2),aD("isTitle",true),sS(5),aD("expanded",a.step===0),sS(22),aD("expanded",a.step===1),sS(17),aD("expanded",a.step===2),sS(22),aD("highlight",a.codeForAccordianExpansion),sS(5),aD("highlightAuto",a.codeForAccordianExpansionTs));},dependencies:[Qf,Kf,jn$1,Vn$1,zt,zn$1,Kt,Hn$1,Kn$1,ya$1,ka$1,$t,Oa$1,tr$1,eg,Jp,Na$1,S,Ib,Eb,Db,Mb,Ya$1,oe,he,le,_],encapsulation:2});}}return l})();var Sa=`  <mat-list role="list">
                <mat-list-item role="listitem">Item 1</mat-list-item>
                <mat-list-item role="listitem">Item 2</mat-list-item>
                <mat-list-item role="listitem">Item 3</mat-list-item>
              </mat-list>
`,fa=`  <mat-list>
                <mat-list-item>
                  <span matListItemTitle class="text-base font-semibold">Title</span>
                  <span matListItemLine class="text-sm">Second line</span>
                </mat-list-item>
                <mat-list-item>
                  <span matListItemTitle class="text-base font-semibold">Title</span>
                  <span matListItemLine class="text-sm">Second line</span>
                </mat-list-item>
              </mat-list>
`,va=`  <mat-list>
                <mat-list-item>
                  <span matListItemTitle class="text-base font-semibold">Title</span>
                  <span matListItemLine class="text-sm">Second line</span>
                  <span matListItemLine class="text-sm">Third line</span>
                </mat-list-item>
                <mat-list-item>
                  <span matListItemTitle class="text-base font-semibold">Title</span>
                  <span matListItemLine class="text-sm"
                    >Second line. This line will truncate.</span
                  >
                  <span class="text-sm">Third line</span>
                </mat-list-item>
              </mat-list>
`,Ta=`  <mat-list style="max-width: 500px">
              <mat-list-item lines="3">
                <span matListItemTitle class="text-base font-semibold">Title</span>
                <span class="text-sm"
                  >Secondary line that will wrap because the list lines is
                  explicitly set to 3 lines. Text inside of a 'matListItemTitle'
                  or 'matListItemLine' will never wrap.
                </span>
              </mat-list-item>
              <mat-list-item lines="3" class="text-sm">
                <span matListItemTitle class="text-base font-semibold">Title</span>
                <span class="text-sm"
                  >Secondary line that will wrap because the list lines is
                  explicitly set to 3 lines. Text inside of a 'matListItemTitle'
                  or 'matListItemLine' will never wrap.
                </span>
              </mat-list-item>
            </mat-list>
`,_a=`  <mat-selection-list #shoes>
                @for(shoe of typesOfShoes; track shoe) {
                <mat-list-option>
                  {{ shoe }}
                </mat-list-option>
                }
              </mat-selection-list>
  
              <p class="text-sm font-semibold p-4 bg-light-primary rounded-md">
                Options selected: {{ shoes.selectedOptions.selected.length }}
              </p>
`,Ma=`  <mat-selection-list #shoes2 [multiple]="false">
                @for(shoe of typesOfShoes; track shoe) {
                <mat-list-option [value]="shoe">
                  {{ shoe }}
                </mat-list-option>
                }
              </mat-selection-list>
  
              <p class="text-sm font-semibold p-4 bg-light-primary rounded-md">
                Option selected:
                {{
                  shoes2.selectedOptions.hasValue()
                    ? shoes2.selectedOptions.selected[0].value
                    : "None"
                }}
              </p>
`,xa=`  <mat-list>
                <div mat-subheader class="text-base mb-4 font-semibold">Folders</div>
                @for(folder of folders; track folder.name) {
                <mat-list-item>
                  <mat-icon matListItemIcon>folder</mat-icon>
                  <div matListItemTitle class="text-base font-semibold">
                    {{ folder.name }}
                  </div>
                  <div matListItemLine class="text-sm">
                    {{ folder.updated | date }}
                  </div>
                </mat-list-item>
                }
  
                <mat-divider></mat-divider>
                <div mat-subheader class="text-base my-4 font-semibold">Notes</div>
                @for(note of notes; track note.name) {
                <mat-list-item>
                  <mat-icon matListItemIcon>note</mat-icon>
                  <div matListItemTitle class="text-base font-semibold">
                    {{ note.name }}
                  </div>
                  <div matListItemLine class="text-sm">
                    {{ note.updated | date }}
                  </div>
                </mat-list-item>
                }
              </mat-list>
`;var Ae=`  import {Component} from '@angular/core';
    import { MatListModule } from '@angular/material/list';

    /**
     * @title List overview
     */
    @Component({
        selector: 'app-lists',
        imports: [MatListModule],
        templateUrl: './lists.component.html'
    })
    export class AppListsComponent {
        
    }
`,it=`  import {Component} from '@angular/core';
    import { MatListModule } from '@angular/material/list';
    import { MaterialModule } from 'src/app/material.module';
    import {DatePipe} from '@angular/common';

    /**
     * @title List overview
     */
    @Component({
        selector: 'app-lists',
        imports: [MatListModule, MaterialModule, DatePipe],
        templateUrl: './lists.component.html'
    })
    export class AppListsComponent {
        typesOfShoes: string[] = ['Loafers', 'Sneakers'];
    }
`;var Ca=(l,c)=>c.name;function xo(l,c){if(l&1&&(ya$2(0,"mat-list-option"),FN(1),nf()),l&2){let s=c.$implicit;sS(),uf(" ",s," ");}}function Co(l,c){if(l&1&&(ya$2(0,"mat-list-option",25),FN(1),nf()),l&2){let s=c.$implicit;aD("value",s),sS(),uf(" ",s," ");}}function Eo(l,c){if(l&1&&(ya$2(0,"mat-list-item")(1,"mat-icon",29),FN(2,"folder"),nf(),ya$2(3,"div",17),FN(4),nf(),ya$2(5,"div",18),FN(6),sA(7,"date"),nf()()),l&2){let s=c.$implicit;sS(4),uf(" ",s.name," "),sS(2),uf(" ",cA(7,2,s.updated)," ");}}function Io(l,c){if(l&1&&(ya$2(0,"mat-list-item")(1,"mat-icon",29),FN(2,"note"),nf(),ya$2(3,"div",17),FN(4),nf(),ya$2(5,"div",18),FN(6),sA(7,"date"),nf()()),l&2){let s=c.$implicit;sS(4),uf(" ",s.name," "),sS(2),uf(" ",cA(7,2,s.updated)," ");}}var Ea=(()=>{class l{constructor(){this.codeForBasicList=Sa,this.codeForBasicListTs=Ae,this.codeForTwolineList=fa,this.codeForTwolineListTs=Ae,this.codeForThreelineList=va,this.codeForThreelineListTs=Ae,this.codeForThreelineTextWrappingList=Ta,this.codeForThreelineTextWrappingListTs=Ae,this.codeForSelectionList=_a,this.codeForSelectionListTs=it,this.codeForSingleSelectionList=Ma,this.codeForSingleSelectionListTs=it,this.codeForSectionsList=xa,this.codeForSectionsListTs=it,this.typesOfShoes=["Loafers","Sneakers"],this.folders=[{name:"Photos",updated:new Date("1/1/26")},{name:"Recipes",updated:new Date("1/17/26")},{name:"Work",updated:new Date("1/28/26")}],this.notes=[{name:"Vacation Itinerary",updated:new Date("2/20/26")},{name:"Kitchen Remodel",updated:new Date("1/18/26")}];}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-lists"]],decls:177,vars:24,consts:[["shoes",""],["shoes2",""],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["role","list"],["role","listitem"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["matListItemTitle","",1,"text-base","font-semibold"],["matListItemLine","",1,"text-sm"],[1,"text-sm"],[2,"max-width","500px"],["lines","3"],["lines","3",1,"text-sm"],[1,"text-sm","font-semibold","p-4","bg-light-primary","rounded-md"],[3,"multiple"],[3,"value"],[1,"col-span-12"],["mat-subheader","",1,"text-base","mb-4","font-semibold"],["mat-subheader","",1,"text-base","my-4","font-semibold"],["matListItemIcon",""]],template:function(m,a){if(m&1&&(ya$2(0,"mat-card",2)(1,"div",3)(2,"mat-card-title",4),FN(3,"Lists"),nf()(),ya$2(4,"mat-card-content",5)(5,"div",6)(6,"div",7)(7,"app-code-view",8)(8,"h4",9),FN(9," Basic "),nf(),ya$2(10,"div",10)(11,"mat-list",11)(12,"mat-list-item",12),FN(13,"Item 1"),nf(),ya$2(14,"mat-list-item",12),FN(15,"Item 2"),nf(),ya$2(16,"mat-list-item",12),FN(17,"Item 3"),nf()()(),ya$2(18,"div",13)(19,"pre"),FN(20,"              "),cD(21,"code",14),FN(22,`
            `),nf()(),ya$2(23,"div",15)(24,"pre"),FN(25,"              "),cD(26,"code",16),FN(27,`
            `),nf()()()(),ya$2(28,"div",7)(29,"app-code-view",8)(30,"h4",9),FN(31," Two Line "),nf(),ya$2(32,"div",10)(33,"mat-list")(34,"mat-list-item")(35,"span",17),FN(36,"Title"),nf(),ya$2(37,"span",18),FN(38,"Second line"),nf()(),ya$2(39,"mat-list-item")(40,"span",17),FN(41,"Title"),nf(),ya$2(42,"span",18),FN(43,"Second line"),nf()()()(),ya$2(44,"div",13)(45,"pre"),FN(46,"              "),cD(47,"code",14),FN(48,`
            `),nf()(),ya$2(49,"div",15)(50,"pre"),FN(51,"              "),cD(52,"code",16),FN(53,`
            `),nf()()()(),ya$2(54,"div",7)(55,"app-code-view",8)(56,"h4",9),FN(57," Three Line "),nf(),ya$2(58,"div",10)(59,"mat-list")(60,"mat-list-item")(61,"span",17),FN(62,"Title"),nf(),ya$2(63,"span",18),FN(64,"Second line"),nf(),ya$2(65,"span",18),FN(66,"Third line"),nf()(),ya$2(67,"mat-list-item")(68,"span",17),FN(69,"Title"),nf(),ya$2(70,"span",18),FN(71,"Second line. This line will truncate."),nf(),ya$2(72,"span",19),FN(73,"Third line"),nf()()()(),ya$2(74,"div",13)(75,"pre"),FN(76,"              "),cD(77,"code",14),FN(78,`
            `),nf()(),ya$2(79,"div",15)(80,"pre"),FN(81,"              "),cD(82,"code",16),FN(83,`
            `),nf()()()(),ya$2(84,"div",7)(85,"app-code-view",8)(86,"h4",9),FN(87," Three Line with Text wrapping "),nf(),ya$2(88,"div",10)(89,"mat-list",20)(90,"mat-list-item",21)(91,"span",17),FN(92,"Title"),nf(),ya$2(93,"span",19),FN(94,"Secondary line that will wrap because the list lines is explicitly set to 3 lines. Text inside of a `matListItemTitle` or `matListItemLine` will never wrap. "),nf()(),ya$2(95,"mat-list-item",22)(96,"span",17),FN(97,"Title"),nf(),ya$2(98,"span",19),FN(99,"Secondary line that will wrap because the list lines is explicitly set to 3 lines. Text inside of a `matListItemTitle` or `matListItemLine` will never wrap. "),nf()()()(),ya$2(100,"div",13)(101,"pre"),FN(102,"              "),cD(103,"code",14),FN(104,`
            `),nf()(),ya$2(105,"div",15)(106,"pre"),FN(107,"              "),cD(108,"code",16),FN(109,`
            `),nf()()()(),ya$2(110,"div",7)(111,"app-code-view",8)(112,"h4",9),FN(113," List with Selection "),nf(),ya$2(114,"div",10)(115,"mat-selection-list",null,0),UM(117,xo,2,1,"mat-list-option",null,HM),nf(),ya$2(119,"p",23),FN(120),nf()(),ya$2(121,"div",13)(122,"pre"),FN(123,"              "),cD(124,"code",14),FN(125,`
            `),nf()(),ya$2(126,"div",15)(127,"pre"),FN(128,"              "),cD(129,"code",16),FN(130,`
            `),nf()()()(),ya$2(131,"div",7)(132,"app-code-view",8)(133,"h4",9),FN(134," List with single Selection "),nf(),ya$2(135,"div",10)(136,"mat-selection-list",24,1),UM(138,Co,2,2,"mat-list-option",25,HM),nf(),ya$2(140,"p",23),FN(141),nf()(),ya$2(142,"div",13)(143,"pre"),FN(144,"              "),cD(145,"code",14),FN(146,`
            `),nf()(),ya$2(147,"div",15)(148,"pre"),FN(149,"              "),cD(150,"code",16),FN(151,`
            `),nf()()()(),ya$2(152,"div",26)(153,"app-code-view",8)(154,"h4",9),FN(155," List with sections "),nf(),ya$2(156,"div",10)(157,"mat-list")(158,"div",27),FN(159,"Folders"),nf(),UM(160,Eo,8,4,"mat-list-item",null,Ca),cD(162,"mat-divider"),ya$2(163,"div",28),FN(164,"Notes"),nf(),UM(165,Io,8,4,"mat-list-item",null,Ca),nf()(),ya$2(167,"div",13)(168,"pre"),FN(169,"              "),cD(170,"code",14),FN(171,`
            `),nf()(),ya$2(172,"div",15)(173,"pre"),FN(174,"              "),cD(175,"code",16),FN(176,`
            `),nf()()()()()()()),m&2){let d=dN(116),p=dN(137);sS(7),aD("isTitle",true),sS(14),aD("highlight",a.codeForBasicList),sS(5),aD("highlightAuto",a.codeForBasicListTs),sS(3),aD("isTitle",true),sS(18),aD("highlight",a.codeForTwolineList),sS(5),aD("highlightAuto",a.codeForTwolineListTs),sS(3),aD("isTitle",true),sS(22),aD("highlight",a.codeForThreelineList),sS(5),aD("highlightAuto",a.codeForThreelineListTs),sS(3),aD("isTitle",true),sS(18),aD("highlight",a.codeForThreelineList),sS(5),aD("highlightAuto",a.codeForThreelineListTs),sS(3),aD("isTitle",true),sS(6),$M(a.typesOfShoes),sS(3),uf(" Options selected: ",d.selectedOptions.selected.length," "),sS(4),aD("highlight",a.codeForSelectionList),sS(5),aD("highlightAuto",a.codeForSelectionListTs),sS(3),aD("isTitle",true),sS(4),aD("multiple",false),sS(2),$M(a.typesOfShoes),sS(3),uf(" Option selected: ",p.selectedOptions.hasValue()?p.selectedOptions.selected[0].value:"None"," "),sS(4),aD("highlight",a.codeForSingleSelectionList),sS(5),aD("highlightAuto",a.codeForSingleSelectionListTs),sS(3),aD("isTitle",true),sS(7),$M(a.folders),sS(5),$M(a.notes),sS(5),aD("highlight",a.codeForSectionsList),sS(5),aD("highlightAuto",a.codeForSectionsListTs);}},dependencies:[sr$1,uh,Os,_h,Es,Is,gh,Yn$1,ar$1,nr$1,Ib,Eb,Db,Mb,ya$1,ka$1,Eg,oe,he,le,_,Ex],encapsulation:2});}}return l})();var Ia=`  <button mat-flat-button color="primary" class="mt-2" [matMenuTriggerFor]="menu">
              Menu
            </button>
            <mat-menu #menu="matMenu" class="cardWithShadow">
              <button mat-menu-item>Item 1</button>
              <button mat-menu-item>Item 2</button>
            </mat-menu>
`,ya=`  <button mat-icon-button [matMenuTriggerFor]="menu" aria-label="Example icon-button with a menu">
                <mat-icon>
                  <i-tabler name="dots" class="size-5!"></i-tabler>
                </mat-icon>
              </button>
              <mat-menu #menu="matMenu" class="cardWithShadow">
                <button mat-menu-item>
                  <mat-icon>dialpad</mat-icon>
                  <span>Redial</span>
                </button>
                <button mat-menu-item disabled>
                  <mat-icon>voicemail</mat-icon>
                  <span>Check voice mail</span>
                </button>
                <button mat-menu-item>
                  <mat-icon>notifications_off</mat-icon>
                  <span>Disable alerts</span>
                </button>
              </mat-menu>
`,Aa=`  <button mat-flat-button color="primary" [matMenuTriggerFor]="animals" class="mt-2">
                Animal index
              </button>
              <mat-menu class="cardWithShadow" #animals="matMenu">
                <button mat-menu-item [matMenuTriggerFor]="vertebrates">
                  Vertebrates
                </button>
                <button mat-menu-item [matMenuTriggerFor]="invertebrates">
                  Invertebrates
                </button>
              </mat-menu>
  
              <mat-menu class="cardWithShadow" #vertebrates="matMenu">
                <button mat-menu-item [matMenuTriggerFor]="fish">Fishes</button>
                <button mat-menu-item [matMenuTriggerFor]="amphibians">
                  Amphibians
                </button>
                <button mat-menu-item [matMenuTriggerFor]="reptiles">
                  Reptiles
                </button>
                <button mat-menu-item>Birds</button>
                <button mat-menu-item>Mammals</button>
              </mat-menu>
  
              <mat-menu class="cardWithShadow" #invertebrates="matMenu">
                <button mat-menu-item>Insects</button>
                <button mat-menu-item>Molluscs</button>
                <button mat-menu-item>Crustaceans</button>
                <button mat-menu-item>Corals</button>
                <button mat-menu-item>Arachnids</button>
                <button mat-menu-item>Velvet worms</button>
                <button mat-menu-item>Horseshoe crabs</button>
              </mat-menu>
  
              <mat-menu class="cardWithShadow" #fish="matMenu">
                <button mat-menu-item>Baikal oilfish</button>
                <button mat-menu-item>Bala shark</button>
                <button mat-menu-item>Ballan wrasse</button>
                <button mat-menu-item>Bamboo shark</button>
                <button mat-menu-item>Banded killifish</button>
              </mat-menu>
  
              <mat-menu class="cardWithShadow" #amphibians="matMenu">
                <button mat-menu-item>Sonoran desert toad</button>
                <button mat-menu-item>Western toad</button>
                <button mat-menu-item>Arroyo toad</button>
                <button mat-menu-item>Yosemite toad</button>
              </mat-menu>
  
              <mat-menu class="cardWithShadow" #reptiles="matMenu">
                <button mat-menu-item>Banded Day Gecko</button>
                <button mat-menu-item>Banded Gila Monster</button>
                <button mat-menu-item>Black Tree Monitor</button>
                <button mat-menu-item>Blue Spiny Lizard</button>
                <button mat-menu-item disabled>Velociraptor</button>
              </mat-menu>
`,Pa=`  <div class="grid grid-cols-12 gap-6">
                <div class="sm:col-span-3 col-span-1">
                  <button mat-flat-button color="primary" class="w-full" [matMenuTriggerFor]="aboveMenu">
                    Above
                  </button>
                  <mat-menu class="cardWithShadow" #aboveMenu="matMenu" yPosition="above">
                    <button mat-menu-item>Item 1</button>
                    <button mat-menu-item>Item 2</button>
                  </mat-menu>
                </div>
                <div class="sm:col-span-3 col-span-1">
                  <button mat-flat-button color="accent" class="w-full" [matMenuTriggerFor]="belowMenu">
                    Below
                  </button>
                  <mat-menu class="cardWithShadow" #belowMenu="matMenu" yPosition="below">
                    <button mat-menu-item>Item 1</button>
                    <button mat-menu-item>Item 2</button>
                  </mat-menu>
                </div>
                <div class="sm:col-span-3 col-span-1">
                  <button mat-flat-button color="warn" class="w-full" [matMenuTriggerFor]="beforeMenu">
                    Before
                  </button>
                  <mat-menu class="cardWithShadow" #beforeMenu="matMenu" xPosition="before">
                    <button mat-menu-item>Item 1</button>
                    <button mat-menu-item>Item 2</button>
                  </mat-menu>
                </div>
                <div class="sm:col-span-3 col-span-1">
                  <button mat-flat-button color="primary" class="w-full" [matMenuTriggerFor]="afterMenu">
                    After
                  </button>
                  <mat-menu class="cardWithShadow" #afterMenu="matMenu" xPosition="after">
                    <button mat-menu-item>Item 1</button>
                    <button mat-menu-item>Item 2</button>
                  </mat-menu>
                </div>
              </div>
`;var Pe=`  import {Component} from '@angular/core';
    import { MatButtonModule } from '@angular/material/button';
    import { MatIconModule } from '@angular/material/icon';
    import { MatMenuModule } from '@angular/material/menu';

    /**
     * @title Divider menu
     */
    @Component({
        selector: 'app-menu',
        imports: [ MatMenuModule, MatIconModule, MatButtonModule],
        templateUrl: './menu.component.html'
    })
    export class AppMenuComponent {
        constructor() {}
    }
`;var wa=(()=>{class l{constructor(){this.codeForMenuBasic=Ia,this.codeForMenuBasicTs=Pe,this.codeForMenuIcons=ya,this.codeForMenuIconsTs=Pe,this.codeForMenuNested=Aa,this.codeForMenuNestedTs=Pe,this.codeForMenuPositions=Pa,this.codeForMenuPositionsTs=Pe;}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-menu"]],decls:201,vars:24,consts:[["menu","matMenu"],["animals","matMenu"],["vertebrates","matMenu"],["invertebrates","matMenu"],["fish","matMenu"],["amphibians","matMenu"],["reptiles","matMenu"],["aboveMenu","matMenu"],["belowMenu","matMenu"],["beforeMenu","matMenu"],["afterMenu","matMenu"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["mat-flat-button","","color","primary",1,"mt-2",3,"matMenuTriggerFor"],[1,"cardWithShadow"],["mat-menu-item",""],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-icon-button","","aria-label","Example icon-button with a menu",1,"",3,"matMenuTriggerFor"],["name","dots"],["mat-menu-item","","disabled",""],["mat-menu-item","",3,"matMenuTriggerFor"],[1,"sm:col-span-3","col-span-12"],["mat-flat-button","","color","primary",1,"w-full",3,"matMenuTriggerFor"],["yPosition","above",1,"cardWithShadow"],["mat-flat-button","","color","accent",1,"w-full",3,"matMenuTriggerFor"],["yPosition","below",1,"cardWithShadow"],["mat-flat-button","","color","warn",1,"w-full",3,"matMenuTriggerFor"],["xPosition","before",1,"cardWithShadow"],["xPosition","after",1,"cardWithShadow"]],template:function(m,a){if(m&1&&(ya$2(0,"mat-card",11)(1,"div",12)(2,"mat-card-title",13),FN(3,"Menu"),nf()(),ya$2(4,"mat-card-content",14)(5,"div",15)(6,"div",16)(7,"app-code-view",17)(8,"h4",18),FN(9," Basic "),nf(),ya$2(10,"div",19)(11,"button",20),FN(12," Menu "),nf(),ya$2(13,"mat-menu",21,0)(15,"button",22),FN(16,"Item 1"),nf(),ya$2(17,"button",22),FN(18,"Item 2"),nf()()(),ya$2(19,"div",23)(20,"pre"),FN(21,"              "),cD(22,"code",24),FN(23,`
            `),nf()(),ya$2(24,"div",25)(25,"pre"),FN(26,"              "),cD(27,"code",26),FN(28,`
            `),nf()()()(),ya$2(29,"div",16)(30,"app-code-view",17)(31,"h4",18),FN(32," with Icons "),nf(),ya$2(33,"div",19)(34,"button",27)(35,"mat-icon"),cD(36,"i-tabler",28),nf()(),ya$2(37,"mat-menu",21,0)(39,"button",22)(40,"mat-icon"),FN(41,"dialpad"),nf(),ya$2(42,"span"),FN(43,"Redial"),nf()(),ya$2(44,"button",29)(45,"mat-icon"),FN(46,"voicemail"),nf(),ya$2(47,"span"),FN(48,"Check voice mail"),nf()(),ya$2(49,"button",22)(50,"mat-icon"),FN(51,"notifications_off"),nf(),ya$2(52,"span"),FN(53,"Disable alerts"),nf()()()(),ya$2(54,"div",23)(55,"pre"),FN(56,"              "),cD(57,"code",24),FN(58,`
            `),nf()(),ya$2(59,"div",25)(60,"pre"),FN(61,"              "),cD(62,"code",26),FN(63,`
            `),nf()()()(),ya$2(64,"div",16)(65,"app-code-view",17)(66,"h4",18),FN(67," Nested Menu "),nf(),ya$2(68,"div",19)(69,"button",20),FN(70," Animal index "),nf(),ya$2(71,"mat-menu",21,1)(73,"button",30),FN(74," Vertebrates "),nf(),ya$2(75,"button",30),FN(76," Invertebrates "),nf()(),ya$2(77,"mat-menu",21,2)(79,"button",30),FN(80,"Fishes"),nf(),ya$2(81,"button",30),FN(82," Amphibians "),nf(),ya$2(83,"button",30),FN(84," Reptiles "),nf(),ya$2(85,"button",22),FN(86,"Birds"),nf(),ya$2(87,"button",22),FN(88,"Mammals"),nf()(),ya$2(89,"mat-menu",21,3)(91,"button",22),FN(92,"Insects"),nf(),ya$2(93,"button",22),FN(94,"Molluscs"),nf(),ya$2(95,"button",22),FN(96,"Crustaceans"),nf(),ya$2(97,"button",22),FN(98,"Corals"),nf(),ya$2(99,"button",22),FN(100,"Arachnids"),nf(),ya$2(101,"button",22),FN(102,"Velvet worms"),nf(),ya$2(103,"button",22),FN(104,"Horseshoe crabs"),nf()(),ya$2(105,"mat-menu",21,4)(107,"button",22),FN(108,"Baikal oilfish"),nf(),ya$2(109,"button",22),FN(110,"Bala shark"),nf(),ya$2(111,"button",22),FN(112,"Ballan wrasse"),nf(),ya$2(113,"button",22),FN(114,"Bamboo shark"),nf(),ya$2(115,"button",22),FN(116,"Banded killifish"),nf()(),ya$2(117,"mat-menu",21,5)(119,"button",22),FN(120,"Sonoran desert toad"),nf(),ya$2(121,"button",22),FN(122,"Western toad"),nf(),ya$2(123,"button",22),FN(124,"Arroyo toad"),nf(),ya$2(125,"button",22),FN(126,"Yosemite toad"),nf()(),ya$2(127,"mat-menu",21,6)(129,"button",22),FN(130,"Banded Day Gecko"),nf(),ya$2(131,"button",22),FN(132,"Banded Gila Monster"),nf(),ya$2(133,"button",22),FN(134,"Black Tree Monitor"),nf(),ya$2(135,"button",22),FN(136,"Blue Spiny Lizard"),nf(),ya$2(137,"button",29),FN(138,"Velociraptor"),nf()()(),ya$2(139,"div",23)(140,"pre"),FN(141,"              "),cD(142,"code",24),FN(143,`
            `),nf()(),ya$2(144,"div",25)(145,"pre"),FN(146,"              "),cD(147,"code",26),FN(148,`
            `),nf()()()(),ya$2(149,"div",16)(150,"app-code-view",17)(151,"h4",18),FN(152," Positions "),nf(),ya$2(153,"div",19)(154,"div",15)(155,"div",31)(156,"button",32),FN(157," Above "),nf(),ya$2(158,"mat-menu",33,7)(160,"button",22),FN(161,"Item 1"),nf(),ya$2(162,"button",22),FN(163,"Item 2"),nf()()(),ya$2(164,"div",31)(165,"button",34),FN(166," Below "),nf(),ya$2(167,"mat-menu",35,8)(169,"button",22),FN(170,"Item 1"),nf(),ya$2(171,"button",22),FN(172,"Item 2"),nf()()(),ya$2(173,"div",31)(174,"button",36),FN(175," Before "),nf(),ya$2(176,"mat-menu",37,9)(178,"button",22),FN(179,"Item 1"),nf(),ya$2(180,"button",22),FN(181,"Item 2"),nf()()(),ya$2(182,"div",31)(183,"button",32),FN(184," After "),nf(),ya$2(185,"mat-menu",38,10)(187,"button",22),FN(188,"Item 1"),nf(),ya$2(189,"button",22),FN(190,"Item 2"),nf()()()()(),ya$2(191,"div",23)(192,"pre"),FN(193,"              "),cD(194,"code",24),FN(195,`
            `),nf()(),ya$2(196,"div",25)(197,"pre"),FN(198,"              "),cD(199,"code",26),FN(200,`
            `),nf()()()()()()()),m&2){let d=dN(14),p=dN(72),x=dN(78),ot=dN(90),Zn=dN(106),$n=dN(118),eo=dN(128),to=dN(159),io=dN(168),ao=dN(177),no=dN(186);sS(7),aD("isTitle",true),sS(4),aD("matMenuTriggerFor",d),sS(11),aD("highlight",a.codeForMenuBasic),sS(5),aD("highlightAuto",a.codeForMenuBasicTs),sS(3),aD("isTitle",true),sS(4),aD("matMenuTriggerFor",d),sS(23),aD("highlight",a.codeForMenuIcons),sS(5),aD("highlightAuto",a.codeForMenuIconsTs),sS(3),aD("isTitle",true),sS(4),aD("matMenuTriggerFor",p),sS(4),aD("matMenuTriggerFor",x),sS(2),aD("matMenuTriggerFor",ot),sS(4),aD("matMenuTriggerFor",Zn),sS(2),aD("matMenuTriggerFor",$n),sS(2),aD("matMenuTriggerFor",eo),sS(59),aD("highlight",a.codeForMenuNested),sS(5),aD("highlightAuto",a.codeForMenuNestedTs),sS(3),aD("isTitle",true),sS(6),aD("matMenuTriggerFor",to),sS(9),aD("matMenuTriggerFor",io),sS(9),aD("matMenuTriggerFor",ao),sS(9),aD("matMenuTriggerFor",no),sS(11),aD("highlight",a.codeForMenuPositions),sS(5),aD("highlightAuto",a.codeForMenuPositionsTs);}},dependencies:[Ib,Eb,Db,Mb,Xa$1,Si,rn$1,sm,ya$1,ka$1,S,Qf,Kf,Ad,oe,he,le,_],encapsulation:2});}}return l})();var Da=`  <mat-paginator
          [length]="100"
          [pageSize]="10"
          [pageSizeOptions]="[5, 10, 25, 100]"
          aria-label="Select page"
        >
        </mat-paginator>
`;var La=`  import {Component} from '@angular/core';
    import { MatPaginatorModule} from '@angular/material/paginator';
    import {JsonPipe} from '@angular/common';
    import {MatSlideToggleModule} from '@angular/material/slide-toggle';
    import {FormsModule} from '@angular/forms';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Divider paginator
     */
    @Component({
      selector: 'app-paginator',
        imports: [
            MatFormFieldModule,
            MatInputModule,
            FormsModule,
            MatSlideToggleModule,
            MatPaginatorModule,
            JsonPipe,
        ],
        templateUrl: './paginator.component.html'
    })
    export class AppPaginatorComponent {
        constructor() {}
    }
`;var yo=()=>[5,10,25,100],Na=(()=>{class l{constructor(){this.codeForPaginatorBasic=Da,this.codeForPaginatorBasicTs=La;}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-paginator"]],decls:20,vars:7,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[3,"isTitle"],["Ctitle",""],["output",""],["aria-label","Select page",3,"length","pageSize","pageSizeOptions"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Paginator"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya$2(8,"div",6),cD(9,"mat-paginator",7),nf(),ya$2(10,"div",8)(11,"pre"),FN(12,"          "),cD(13,"code",9),FN(14,`
        `),nf()(),ya$2(15,"div",10)(16,"pre"),FN(17,"          "),cD(18,"code",11),FN(19,`
        `),nf()()()()()),m&2&&(sS(5),aD("isTitle",true),sS(4),aD("length",100)("pageSize",10)("pageSizeOptions",KN(6,yo)),sS(4),aD("highlight",a.codeForPaginatorBasic),sS(5),aD("highlightAuto",a.codeForPaginatorBasicTs));},dependencies:[$t,eg,Vh,rn$2,to,Fi$1,Ib,Eb,Db,Mb,oe,he,le,_],encapsulation:2});}}return l})();var Fa=`  <mat-spinner></mat-spinner>
`,Ba=`  <h2 class="font-semibold mb-4 example-h2">Progress spinner configuration</h2>

        <section class="example-section">
          <label class="example-margin">Mode:</label>
          <mat-radio-group [(ngModel)]="mode">
            <mat-radio-button class="example-margin" value="determinate">
              Determinate
            </mat-radio-button>
            <mat-radio-button class="example-margin" value="indeterminate">
              Indeterminate
            </mat-radio-button>
          </mat-radio-group>
        </section>

        @if (mode === 'determinate') {
          <section class="example-section">
            <label class="example-margin">Progress:</label>
            <mat-slider class="example-margin">
              <input type="range" [(ngModel)]="value" matSliderThumb>
            </mat-slider>
          </section>
        }

        <div class="p-6 rounded-md bg-light-primary mt-4">
          <h2 class="text-base font-semibold mb-4 example-h2">Result</h2>

          <mat-progress-spinner
              class="example-margin"
              [mode]="mode"
              [value]="value">
          </mat-progress-spinner>
        </div>
`;var ka=`  import {Component} from '@angular/core';
    import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';

    /**
     * @title Divider Progress snipper
     */
    @Component({
      selector: 'app-progress-snipper',
          imports: [MatProgressSpinnerModule],
          templateUrl: './progress-snipper.component.html'
    })
    export class AppProgressSnipperComponent {
        constructor() {}
    }
`,Oa=`  import {Component} from '@angular/core';
    import {MatProgressSpinnerModule} from '@angular/material/progress-spinner';

    /**
     * @title Divider Progress snipper
     */
    @Component({
      selector: 'app-progress-snipper',
        imports: [MatCardModule, MatRadioModule, FormsModule, MatSliderModule, MatProgressSpinnerModule],
        templateUrl: './progress-snipper.component.html'
    })
    export class AppProgressSnipperComponent {
        constructor() {}

        mode: ProgressSpinnerMode = 'determinate';
        value = 50;

    }
`;function Po(l,c){if(l&1){let s=QM();ya$2(0,"section",12)(1,"label",13),FN(2,"Progress:"),nf(),ya$2(3,"mat-slider",13)(4,"input",20),GD("ngModelChange",function(a){kh(s);let d=rN();return jN(d.value,a)||(d.value=a),Ph$1(a)}),nf(),t_(),nf()();}if(l&2){let s=rN();sS(4),$D("ngModel",s.value),r_();}}var Ha=(()=>{class l{constructor(){this.codeForProgressSpinnerBasic=Fa,this.codeForProgressSpinnerBasicTs=ka,this.codeForProgressSpinnerConfigurable=Ba,this.codeForProgressSpinnerConfigurableTs=Oa,this.mode="determinate",this.value=50;}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-progress-snipper"]],decls:49,vars:10,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"font-semibold","mb-4","example-h2"],[1,"example-section"],[1,"example-margin"],[3,"ngModelChange","ngModel"],["value","determinate",1,"example-margin"],["value","indeterminate",1,"example-margin"],[1,"p-6","rounded-md","bg-light-primary","mt-4"],[1,"text-base","font-semibold","mb-4","example-h2"],[1,"example-margin",3,"mode","value"],["type","range","matSliderThumb","",3,"ngModelChange","ngModel"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Progress Spinner"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya$2(8,"div",6),cD(9,"mat-spinner"),nf(),ya$2(10,"div",7)(11,"pre"),FN(12,"          "),cD(13,"code",8),FN(14,`
        `),nf()(),ya$2(15,"div",9)(16,"pre"),FN(17,"          "),cD(18,"code",10),FN(19,`
        `),nf()()(),ya$2(20,"app-code-view",4)(21,"h4",5),FN(22," Configurable "),nf(),ya$2(23,"div",6)(24,"h2",11),FN(25,"Progress spinner configuration"),nf(),ya$2(26,"section",12)(27,"label",13),FN(28,"Mode:"),nf(),ya$2(29,"mat-radio-group",14),GD("ngModelChange",function(p){return jN(a.mode,p)||(a.mode=p),p}),ya$2(30,"mat-radio-button",15),FN(31," Determinate "),nf(),ya$2(32,"mat-radio-button",16),FN(33," Indeterminate "),nf()(),t_(),nf(),jM(34,Po,5,1,"section",12),ya$2(35,"div",17)(36,"h2",18),FN(37,"Result"),nf(),cD(38,"mat-progress-spinner",19),nf()(),ya$2(39,"div",7)(40,"pre"),FN(41,"          "),cD(42,"code",8),FN(43,`
        `),nf()(),ya$2(44,"div",9)(45,"pre"),FN(46,"          "),cD(47,"code",10),FN(48,`
        `),nf()()()()()),m&2&&(sS(5),aD("isTitle",true),sS(8),aD("highlight",a.codeForProgressSpinnerBasic),sS(5),aD("highlightAuto",a.codeForProgressSpinnerBasicTs),sS(2),aD("isTitle",true),sS(9),$D("ngModel",a.mode),r_(),sS(5),BM(a.mode==="determinate"?34:-1),sS(4),aD("mode",a.mode)("value",a.value),sS(4),aD("highlight",a.codeForProgressSpinnerConfigurable),sS(5),aD("highlightAuto",a.codeForProgressSpinnerConfigurableTs));},dependencies:[Ib,Eb,Db,Mb,Ya$2,Mo,ja$1,Vh,jo$1,Fl,Dh,Al,qa$1,Rc,Wa$1,En$1,In$1,oe,he,le,_],encapsulation:2});}}return l})();var Ga=`  <mat-progress-bar mode="determinate" value="40"></mat-progress-bar>
`,Wa=`  <mat-progress-bar mode="indeterminate"></mat-progress-bar>
`,Va=`  <mat-progress-bar mode="query"></mat-progress-bar>
`,Ua=`  <mat-progress-bar mode="buffer"></mat-progress-bar>
`,za=`  <section class="example-section">
      <label class="example-margin">Mode:</label>
      <mat-radio-group [(ngModel)]="mode">
        <mat-radio-button class="example-margin" value="determinate">
          Determinate
        </mat-radio-button>
        <mat-radio-button class="example-margin" value="indeterminate">
          Indeterminate
        </mat-radio-button>
        <mat-radio-button class="example-margin" value="buffer">
          Buffer
        </mat-radio-button>
        <mat-radio-button class="example-margin" value="query">
          Query
        </mat-radio-button>
      </mat-radio-group>
    </section>

    @if (mode === 'determinate' || mode === 'buffer') {
      <section class="example-section">
        <label class="example-margin">Progress:</label>
        <mat-slider class="example-margin">
          <input type="range" [(ngModel)]="value" matSliderThumb>
        </mat-slider>
      </section>
    }
    @if (mode === 'buffer') {
      <section class="example-section">
        <label class="example-margin">Buffer:</label>
        <mat-slider class="example-margin">
          <input type="range" [(ngModel)]="bufferValue" matSliderThumb>
        </mat-slider>
      </section>
    }

    <div class="p-6 rounded-md bg-light-primary mt-4">
          <h2 class="text-base font-semibold mb-4 example-h2">Result</h2>
          <section class="example-section">
            <mat-progress-bar
                class="example-margin"
                [mode]="mode"
                [value]="value"
                [bufferValue]="bufferValue">
            </mat-progress-bar>
          </section>
        </div>
`;var we=`  import {Component} from '@angular/core';
    import {MatProgressBarModule} from '@angular/material/progress-bar';

    /**
     * @title Divider Progress
     */
    @Component({
      selector: 'app-progress',
        imports: [MatProgressBarModule],
        templateUrl: './progress.component.html'
    })
    export class AppProgressComponent {
        constructor() {}
    }
`,ja=`  import {Component} from '@angular/core';
    import {ProgressBarMode, MatProgressBarModule} from '@angular/material/progress-bar';
    import {MatSliderModule} from '@angular/material/slider';
    import {FormsModule} from '@angular/forms';
    import {MatRadioModule} from '@angular/material/radio';
    import {MatCardModule} from '@angular/material/card';

    /**
     * @title Divider Progress
     */
    @Component({
      selector: 'app-progress',
        imports: [MatCardModule, MatRadioModule, FormsModule, MatSliderModule, MatProgressBarModule],
        templateUrl: './progress.component.html'
    })
    export class AppProgressComponent {
        constructor() {}

        mode: ProgressBarMode = 'determinate';
        value = 50;
        bufferValue = 75;
        
    }
`;function wo(l,c){if(l&1){let s=QM();ya$2(0,"section",15)(1,"label",16),FN(2,"Progress:"),nf(),ya$2(3,"mat-slider",16)(4,"input",25),GD("ngModelChange",function(a){kh(s);let d=rN();return jN(d.value,a)||(d.value=a),Ph$1(a)}),nf(),t_(),nf()();}if(l&2){let s=rN();sS(4),$D("ngModel",s.value),r_();}}function Do(l,c){if(l&1){let s=QM();ya$2(0,"section",15)(1,"label",16),FN(2,"Buffer:"),nf(),ya$2(3,"mat-slider",16)(4,"input",25),GD("ngModelChange",function(a){kh(s);let d=rN();return jN(d.bufferValue,a)||(d.bufferValue=a),Ph$1(a)}),nf(),t_(),nf()();}if(l&2){let s=rN();sS(4),$D("ngModel",s.bufferValue),r_();}}var Ka=(()=>{class l{constructor(){this.codeForProgressDeterminate=Ga,this.codeForProgressDeterminateTs=we,this.codeForProgressIndeterminate=Wa,this.codeForProgressIndeterminateTs=we,this.codeForProgressQuery=Va,this.codeForProgressQueryTs=we,this.codeForProgressBuffer=Ua,this.codeForProgressBufferTs=we,this.codeForProgressConfigurable=za,this.codeForProgressConfigurableTs=ja,this.mode="determinate",this.value=50,this.bufferValue=75;}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-progress"]],decls:98,vars:21,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["mode","determinate","value","40"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mode","indeterminate"],["mode","query"],["mode","buffer"],[1,"example-section"],[1,"example-margin"],[3,"ngModelChange","ngModel"],["value","determinate",1,"example-margin"],["value","indeterminate",1,"example-margin"],["value","buffer",1,"example-margin"],["value","query",1,"example-margin"],[1,"p-6","rounded-md","bg-light-primary","mt-4"],[1,"text-base","font-semibold","mb-4","example-h2"],[1,"example-margin",3,"mode","value","bufferValue"],["type","range","matSliderThumb","",3,"ngModelChange","ngModel"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Progress bar"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Determinate "),nf(),ya$2(8,"div",6),cD(9,"mat-progress-bar",7),nf(),ya$2(10,"div",8)(11,"pre"),FN(12,"          "),cD(13,"code",9),FN(14,`
        `),nf()(),ya$2(15,"div",10)(16,"pre"),FN(17,"          "),cD(18,"code",11),FN(19,`
        `),nf()()(),ya$2(20,"app-code-view",4)(21,"h4",5),FN(22," Indeterminate "),nf(),ya$2(23,"div",6),cD(24,"mat-progress-bar",12),nf(),ya$2(25,"div",8)(26,"pre"),FN(27,"          "),cD(28,"code",9),FN(29,`
        `),nf()(),ya$2(30,"div",10)(31,"pre"),FN(32,"          "),cD(33,"code",11),FN(34,`
        `),nf()()(),ya$2(35,"app-code-view",4)(36,"h4",5),FN(37," Query "),nf(),ya$2(38,"div",6),cD(39,"mat-progress-bar",13),nf(),ya$2(40,"div",8)(41,"pre"),FN(42,"          "),cD(43,"code",9),FN(44,`
        `),nf()(),ya$2(45,"div",10)(46,"pre"),FN(47,"          "),cD(48,"code",11),FN(49,`
        `),nf()()(),ya$2(50,"app-code-view",4)(51,"h4",5),FN(52," Buffer "),nf(),ya$2(53,"div",6),cD(54,"mat-progress-bar",14),nf(),ya$2(55,"div",8)(56,"pre"),FN(57,"          "),cD(58,"code",9),FN(59,`
        `),nf()(),ya$2(60,"div",10)(61,"pre"),FN(62,"          "),cD(63,"code",11),FN(64,`
        `),nf()()(),ya$2(65,"app-code-view",4)(66,"h4",5),FN(67," Configurable "),nf(),ya$2(68,"div",6)(69,"section",15)(70,"label",16),FN(71,"Mode:"),nf(),ya$2(72,"mat-radio-group",17),GD("ngModelChange",function(p){return jN(a.mode,p)||(a.mode=p),p}),ya$2(73,"mat-radio-button",18),FN(74," Determinate "),nf(),ya$2(75,"mat-radio-button",19),FN(76," Indeterminate "),nf(),ya$2(77,"mat-radio-button",20),FN(78," Buffer "),nf(),ya$2(79,"mat-radio-button",21),FN(80," Query "),nf()(),t_(),nf(),jM(81,wo,5,1,"section",15),jM(82,Do,5,1,"section",15),ya$2(83,"div",22)(84,"h2",23),FN(85,"Result"),nf(),ya$2(86,"section",15),cD(87,"mat-progress-bar",24),nf()()(),ya$2(88,"div",8)(89,"pre"),FN(90,"          "),cD(91,"code",9),FN(92,`
        `),nf()(),ya$2(93,"div",10)(94,"pre"),FN(95,"          "),cD(96,"code",11),FN(97,`
        `),nf()()()()()),m&2&&(sS(5),aD("isTitle",true),sS(8),aD("highlight",a.codeForProgressDeterminate),sS(5),aD("highlightAuto",a.codeForProgressDeterminateTs),sS(2),aD("isTitle",true),sS(8),aD("highlight",a.codeForProgressIndeterminate),sS(5),aD("highlightAuto",a.codeForProgressIndeterminateTs),sS(2),aD("isTitle",true),sS(8),aD("highlight",a.codeForProgressQuery),sS(5),aD("highlightAuto",a.codeForProgressQueryTs),sS(2),aD("isTitle",true),sS(8),aD("highlight",a.codeForProgressBuffer),sS(5),aD("highlightAuto",a.codeForProgressBufferTs),sS(2),aD("isTitle",true),sS(7),$D("ngModel",a.mode),r_(),sS(9),BM(a.mode==="determinate"||a.mode==="buffer"?81:-1),sS(),BM(a.mode==="buffer"?82:-1),sS(5),aD("mode",a.mode)("value",a.value)("bufferValue",a.bufferValue),sS(4),aD("highlight",a.codeForProgressConfigurable),sS(5),aD("highlightAuto",a.codeForProgressConfigurableTs));},dependencies:[wr,tu,Ib,Eb,Db,Mb,Vh,jo$1,Fl,Dh,Al,qa$1,Rc,Wa$1,Ya$2,Mo,ja$1,oe,he,le,_],encapsulation:2});}}return l})();var Xa=`  <mat-checkbox [(ngModel)]="centered" class="example-ripple-checkbox" color="primary">Centered</mat-checkbox>
    <mat-checkbox [(ngModel)]="disabled" class="example-ripple-checkbox" color="primary">Disabled</mat-checkbox>
    <mat-checkbox [(ngModel)]="unbounded" class="example-ripple-checkbox" color="primary">Unbounded</mat-checkbox>
    <div>
      <mat-form-field class="example-ripple-form-field mx-1" appearance="outline">
        <mat-label>Radius</mat-label>
        <input matInput [(ngModel)]="radius" type="number" />
      </mat-form-field>
      <mat-form-field class="example-ripple-form-field mx-1" appearance="outline">
        <mat-label>Color</mat-label>
        <input matInput [(ngModel)]="color" type="text" />
      </mat-form-field>
    </div>
    <div class="example-ripple-container cursor-pointer text-center w-[300px] h-[300px] leading-[300px] select-none cardWithShadow" matRipple [matRippleCentered]="centered"
      [matRippleDisabled]="disabled" [matRippleUnbounded]="unbounded" [matRippleRadius]="radius"
      [matRippleColor]="color">
      Click me
    </div>
`;var Qa=`  import {Component} from '@angular/core';
    import {MatRippleModule} from '@angular/material/core';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {FormsModule} from '@angular/forms';
    import { MatCardModule } from '@angular/material/card';
    import {MatCheckboxModule} from '@angular/material/checkbox';

    /**
     * @title Divider Progress snipper
     */
    @Component({
      selector: 'app-ripples',
        imports: [MatCheckboxModule, FormsModule, MatFormFieldModule, MatInputModule, MatRippleModule, MatCardModule],
        templateUrl: './ripples.component.html',
    })
    export class AppRipplesComponent {
        constructor() {}

        centered = false;
        disabled = false;
        unbounded = false;

        radius: number;
        color: string;

    }
`;var qa=(()=>{class l{constructor(){this.codeForRipple=Xa,this.codeForRippleTs=Qa,this.centered=false,this.disabled=false,this.unbounded=false;}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-ripples"]],decls:31,vars:13,consts:[[3,"isTitle"],["Ctitle",""],["output",""],["color","primary",1,"example-ripple-checkbox",3,"ngModelChange","ngModel"],["appearance","outline",1,"example-ripple-form-field","mx-1"],["matInput","","type","number",3,"ngModelChange","ngModel"],["matInput","","type","text",3,"ngModelChange","ngModel"],["matRipple","",1,"example-ripple-container","cursor-pointer","text-center","w-[300px]","h-[300px]","leading-[300px]","select-none","cardWithShadow",3,"matRippleCentered","matRippleDisabled","matRippleUnbounded","matRippleRadius","matRippleColor"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"]],template:function(m,a){m&1&&(ya$2(0,"app-code-view",0)(1,"h4",1),FN(2," Ripples "),nf(),ya$2(3,"div",2)(4,"mat-checkbox",3),GD("ngModelChange",function(p){return jN(a.centered,p)||(a.centered=p),p}),FN(5,"Centered"),nf(),t_(),ya$2(6,"mat-checkbox",3),GD("ngModelChange",function(p){return jN(a.disabled,p)||(a.disabled=p),p}),FN(7,"Disabled"),nf(),t_(),ya$2(8,"mat-checkbox",3),GD("ngModelChange",function(p){return jN(a.unbounded,p)||(a.unbounded=p),p}),FN(9,"Unbounded"),nf(),t_(),ya$2(10,"div")(11,"mat-form-field",4)(12,"mat-label"),FN(13,"Radius"),nf(),ya$2(14,"input",5),GD("ngModelChange",function(p){return jN(a.radius,p)||(a.radius=p),p}),nf(),t_(),nf(),ya$2(15,"mat-form-field",4)(16,"mat-label"),FN(17,"Color"),nf(),ya$2(18,"input",6),GD("ngModelChange",function(p){return jN(a.color,p)||(a.color=p),p}),nf(),t_(),nf()(),ya$2(19,"div",7),FN(20," Click me "),nf()(),ya$2(21,"div",8)(22,"pre"),FN(23,"      "),cD(24,"code",9),FN(25,`
    `),nf()(),ya$2(26,"div",10)(27,"pre"),FN(28,"      "),cD(29,"code",11),FN(30,`
    `),nf()()()),m&2&&(aD("isTitle",true),sS(4),$D("ngModel",a.centered),r_(),sS(2),$D("ngModel",a.disabled),r_(),sS(2),$D("ngModel",a.unbounded),r_(),sS(6),$D("ngModel",a.radius),r_(),sS(4),$D("ngModel",a.color),r_(),sS(),aD("matRippleCentered",a.centered)("matRippleDisabled",a.disabled)("matRippleUnbounded",a.unbounded)("matRippleRadius",a.radius)("matRippleColor",a.color),sS(5),aD("highlight",a.codeForRipple),sS(5),aD("highlightAuto",a.codeForRippleTs));},dependencies:[Gn$1,nn$1,Vh,jo$1,Il,Dh,Al,$t,Oa$1,tr$1,eg,Jp,qn$1,Ao,Ib,oe,he,le,_],encapsulation:2});}}return l})();var Ya=`  <mat-slide-toggle color="primary">Slide me!</mat-slide-toggle>
`,Ja=`  <h4 class="font-medium text-base mb-4">Slide Toggle using a simple NgModel.</h4>

        <mat-slide-toggle [(ngModel)]="isChecked">Slide Toggle Checked: {{isChecked}}</mat-slide-toggle>

        <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 md:col-span-6">
            <h4 class="font-medium text-base mb-4 mt-5">Slide Toggle inside of a Template-driven form</h4>

            <form #form="ngForm" (ngSubmit)="alertFormValues(form.form)">
              <div class="flex flex-col gap-3 ">
                <mat-slide-toggle ngModel name="enableWifi">Enable Wifi</mat-slide-toggle>
                <mat-slide-toggle ngModel name="acceptTerms" required>Accept Terms of Service</mat-slide-toggle>
                <div>
                  <button mat-flat-button type="submit">Save Settings</button>
                </div>
              </div>
            </form>
          </div>
          <div class="col-span-12 md:col-span-6">
            <h4 class="font-medium text-base mb-4 mt-5">Slide Toggle inside of a Reactive form</h4>

            <form [formGroup]="formGroup" (ngSubmit)="alertFormValues(formGroup)" ngNativeValidate>
              <div class="flex flex-col gap-3 ">
                <mat-slide-toggle formControlName="enableWifi">Enable Wifi</mat-slide-toggle>
                <mat-slide-toggle formControlName="acceptTerms">Accept Terms of Service</mat-slide-toggle>

                <h4 class="font-medium text-base mb-4 mt-5">Form Group Status: {{formGroup.status}}</h4>
                <div>
                  <button mat-flat-button type="submit">Save Settings</button>
                </div>
              </div>
            </form>
          </div>
        </div>
`,Za=`  <h2 class="example-h2 font-semibold mb-4">Slide toggle configuration</h2>

        <section class="example-section">
          <mat-checkbox class="example-margin" [(ngModel)]="checked">Checked</mat-checkbox>
        </section>

        <section class="example-section">
          <mat-checkbox class="example-margin" [(ngModel)]="disabled">Disabled</mat-checkbox>
        </section>

        <div class="p-6 rounded-md bg-light-primary mt-4">
          <h2 class="text-base font-semibold mb-4 example-h2">Result</h2>

          <section class="example-section">
            <mat-slide-toggle
                class="example-margin"
                [checked]="checked"
                [disabled]="disabled">
              Slide me!
            </mat-slide-toggle>
          </section>
`;var $a=`  import {Component} from '@angular/core';
    import {MatSlideToggleModule} from '@angular/material/slide-toggle';

    /**
     * @title slide-toggle
     */
    @Component({
      selector: 'app-slide-toggle',
        imports: [MatSlideToggleModule],
        templateUrl: './slide-toggle.component.html'
    })
    export class AppSlideToggleComponent {
        constructor() {}
    }
`,en=`  import {Component, inject} from '@angular/core';
    import {MatSlideToggleModule} from '@angular/material/slide-toggle';
    import {FormBuilder, FormGroup, Validators, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {MatButtonModule} from '@angular/material/button';
    import { MatSlideToggleModule} from '@angular/material/slide-toggle';

    /**
     * @title Slide-toggle with forms
     */
    @Component({
      selector: 'app-slide-toggle',
        imports: [MatSlideToggleModule, FormsModule, MatButtonModule, ReactiveFormsModule,],
        templateUrl: './slide-toggle.component.html'
    })
    export class AppSlideToggleComponent {
        constructor() {}

        private _formBuilder = inject(FormBuilder);

        isChecked = true;
        formGroup = this._formBuilder.group({
            enableWifi: '',
            acceptTerms: ['', Validators.requiredTrue],
        });

        alertFormValues(formGroup: FormGroup) {
            alert(JSON.stringify(formGroup.value, null, 2));
        }
    }
`,tn=`  import {Component} from '@angular/core';
    import {MatSlideToggleModule} from '@angular/material/slide-toggle';
    import {MatCheckboxModule} from '@angular/material/checkbox';
    import {FormsModule} from '@angular/forms';
    import {MatRadioModule} from '@angular/material/radio';
    import {MatCardModule} from '@angular/material/card';

    /**
     * @title Configurable slide-toggle
     */
    @Component({
      selector: 'app-slide-toggle',
        imports: [MatCardModule, MatRadioModule, FormsModule, MatCheckboxModule, MatSlideToggleModule],
        templateUrl: './slide-toggle.component.html'
    })
    export class AppSlideToggleComponent {
        constructor() {}

        checked = false;
        disabled = false;
    }
`;var an=(()=>{class l{constructor(){this.codeForSlideToggleBasic=Ya,this.codeForSlideToggleBasicTs=$a,this.codeForSlideToggleForm=Ja,this.codeForSlideToggleFormTs=en,this.codeForSlideToggleConfiguration=Za,this.codeForSlideToggleConfigurationTs=tn,this.checked=false,this.disabled=false,this._formBuilder=g(Wl),this.isChecked=true,this.formGroup=this._formBuilder.group({enableWifi:"",acceptTerms:["",$e.requiredTrue]});}alertFormValues(s){alert(JSON.stringify(s.value,null,2));}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-slide-toggle"]],decls:95,vars:17,consts:[["form","ngForm"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["color","primary"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"font-medium","text-base","mb-4"],[3,"ngModelChange","ngModel"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","md:col-span-6"],[1,"font-medium","text-base","mb-4","mt-5"],[3,"ngSubmit"],[1,"flex","flex-col","gap-3"],["ngModel","","name","enableWifi"],["ngModel","","name","acceptTerms","required",""],["mat-flat-button","","type","submit"],["ngNativeValidate","",3,"ngSubmit","formGroup"],["formControlName","enableWifi"],["formControlName","acceptTerms"],[1,"example-h2","font-semibold","mb-4"],[1,"example-section"],[1,"example-margin",3,"ngModelChange","ngModel"],[1,"p-6","rounded-md","bg-light-primary","mt-4"],[1,"text-base","font-semibold","mb-4","example-h2"],[1,"example-margin",3,"checked","disabled"]],template:function(m,a){if(m&1){let d=QM();ya$2(0,"mat-card",1)(1,"div",2)(2,"mat-card-title",3),FN(3,"Slide Toggle"),nf()(),ya$2(4,"mat-card-content",4)(5,"app-code-view",5)(6,"h4",6),FN(7," Basic "),nf(),ya$2(8,"div",7)(9,"mat-slide-toggle",8),FN(10,"Slide me!"),nf()(),ya$2(11,"div",9)(12,"pre"),FN(13,"          "),cD(14,"code",10),FN(15,`
        `),nf()(),ya$2(16,"div",11)(17,"pre"),FN(18,"          "),cD(19,"code",12),FN(20,`
        `),nf()()(),ya$2(21,"app-code-view",5)(22,"h4",6),FN(23," Forms "),nf(),ya$2(24,"div",7)(25,"h4",13),FN(26,"Slide Toggle using a simple NgModel."),nf(),ya$2(27,"mat-slide-toggle",14),GD("ngModelChange",function(x){return kh(d),jN(a.isChecked,x)||(a.isChecked=x),Ph$1(x)}),FN(28),nf(),t_(),ya$2(29,"div",15)(30,"div",16)(31,"h4",17),FN(32,"Slide Toggle inside of a Template-driven form"),nf(),ya$2(33,"form",18,0),mD("ngSubmit",function(){kh(d);let x=dN(34);return Ph$1(a.alertFormValues(x.form))}),ya$2(35,"div",19)(36,"mat-slide-toggle",20),FN(37,"Enable Wifi"),nf(),t_(),ya$2(38,"mat-slide-toggle",21),FN(39,"Accept Terms of Service"),nf(),t_(),ya$2(40,"div")(41,"button",22),FN(42,"Save Settings"),nf()()()()(),ya$2(43,"div",16)(44,"h4",17),FN(45,"Slide Toggle inside of a Reactive form"),nf(),ya$2(46,"form",23),mD("ngSubmit",function(){return a.alertFormValues(a.formGroup)}),ya$2(47,"div",19)(48,"mat-slide-toggle",24),FN(49,"Enable Wifi"),nf(),t_(),ya$2(50,"mat-slide-toggle",25),FN(51,"Accept Terms of Service"),nf(),t_(),ya$2(52,"h4",17),FN(53),nf(),ya$2(54,"div")(55,"button",22),FN(56,"Save Settings"),nf()()()()()()(),ya$2(57,"div",9)(58,"pre"),FN(59,"          "),cD(60,"code",10),FN(61,`
        `),nf()(),ya$2(62,"div",11)(63,"pre"),FN(64,"          "),cD(65,"code",12),FN(66,`
        `),nf()()(),ya$2(67,"app-code-view",5)(68,"h4",6),FN(69," Configuration "),nf(),ya$2(70,"div",7)(71,"h2",26),FN(72,"Slide toggle configuration"),nf(),ya$2(73,"section",27)(74,"mat-checkbox",28),GD("ngModelChange",function(x){return kh(d),jN(a.checked,x)||(a.checked=x),Ph$1(x)}),FN(75,"Checked"),nf(),t_(),nf(),ya$2(76,"section",27)(77,"mat-checkbox",28),GD("ngModelChange",function(x){return kh(d),jN(a.disabled,x)||(a.disabled=x),Ph$1(x)}),FN(78,"Disabled"),nf(),t_(),nf(),ya$2(79,"div",29)(80,"h2",30),FN(81,"Result"),nf(),ya$2(82,"section",27)(83,"mat-slide-toggle",31),FN(84," Slide me! "),nf()()()(),ya$2(85,"div",9)(86,"pre"),FN(87,"          "),cD(88,"code",10),FN(89,`
        `),nf()(),ya$2(90,"div",11)(91,"pre"),FN(92,"          "),cD(93,"code",12),FN(94,`
        `),nf()()()()();}m&2&&(sS(5),aD("isTitle",true),sS(9),aD("highlight",a.codeForSlideToggleBasic),sS(5),aD("highlightAuto",a.codeForSlideToggleBasicTs),sS(2),aD("isTitle",true),sS(6),$D("ngModel",a.isChecked),r_(),sS(),uf("Slide Toggle Checked: ",a.isChecked),sS(8),r_(),sS(2),r_(),sS(8),aD("formGroup",a.formGroup),sS(2),r_(),sS(2),r_(),sS(3),uf("Form Group Status: ",a.formGroup.status),sS(7),aD("highlight",a.codeForSlideToggleForm),sS(5),aD("highlightAuto",a.codeForSlideToggleFormTs),sS(2),aD("isTitle",true),sS(7),$D("ngModel",a.checked),r_(),sS(3),$D("ngModel",a.disabled),r_(),sS(6),aD("checked",a.checked)("disabled",a.disabled),sS(5),aD("highlight",a.codeForSlideToggleConfiguration),sS(5),aD("highlightAuto",a.codeForSlideToggleConfigurationTs));},dependencies:[Ib,Eb,Db,Mb,Ya$2,Vh,Oh,Dh,Sh,ra$1,Al,Ht,Gn$1,nn$1,rn$2,Mt,Ph,Ut$1,Ll,Qf,Kf,oe,he,le,_],encapsulation:2});}}return l})();var nn=`  <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 lg:col-span-3">
            <mat-form-field class="w-full" appearance="outline">
              <mat-label>Value</mat-label>
              <input matInput type="number" [(ngModel)]="value" />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-3">
            <mat-form-field class="w-full" appearance="outline">
              <mat-label>Min value</mat-label>
              <input matInput type="number" [(ngModel)]="min" />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-3">
            <mat-form-field class="w-full" appearance="outline">
              <mat-label>Max value</mat-label>
              <input matInput type="number" [(ngModel)]="max" />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-3">
            <mat-form-field class="w-full" appearance="outline">
              <mat-label>Step size</mat-label>
              <input matInput type="number" [(ngModel)]="step" />
            </mat-form-field>
          </div>
        </div>

        <section class="example-section">
          <mat-checkbox [(ngModel)]="showTicks" color="primary">Show ticks</mat-checkbox>
        </section>

        <section class="example-section">
          <mat-checkbox [(ngModel)]="thumbLabel" color="primary">Show thumb label</mat-checkbox>
        </section>

        <section class="example-section">
          <mat-checkbox [(ngModel)]="disabled" color="primary">Disabled</mat-checkbox>
        </section>

        <div class="p-6 rounded-md bg-light-primary mt-4">
          <h2 class="text-base font-semibold mb-4">Result</h2>

          <div>
            <label id="example-name-label" class="font-semibold text-sm">Value :
            </label>
            <label class="font-medium text-sm">{{ value }}</label>
          </div>
          <mat-slider class="example-margin" [disabled]="disabled" [max]="max" [min]="min" [step]="step"
            [discrete]="thumbLabel" [showTickMarks]="showTicks">
            <input matSliderThumb [(ngModel)]="value" />
          </mat-slider>
        </div>
`,on=`  <mat-slider min="0" max="100000" step="1000" showTickMarks discrete [displayWith]="formatLabel">
              <input matSliderThumb />
            </mat-slider>
`,rn=`  <mat-slider>
              <input matSliderThumb />
            </mat-slider>
`,ln=`  <mat-slider min="200" max="500">
              <input value="300" matSliderStartThumb />
              <input value="400" matSliderEndThumb />
            </mat-slider>
`;var mn=`  import {Component} from '@angular/core';
    import {MatSliderModule} from '@angular/material/slider';
    import {MatCheckboxModule} from '@angular/material/checkbox';
    import {FormsModule} from '@angular/forms';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';
    import {MatCardModule} from '@angular/material/card';

    /**
     * @title Configurable slider
     */
    @Component({
      selector: 'app-slider',
        imports: [
            MatCardModule,
            MatFormFieldModule,
            MatInputModule,
            FormsModule,
            MatCheckboxModule,
            MatSliderModule,
        ],
        templateUrl: './slider.component.html'
    })
    export class AppSliderComponent {
        constructor() {}

        disabled = false;
        max = 100;
        min = 0;
        showTicks = false;
        step = 1;
        thumbLabel = false;
        value = 0;
    }
`,sn=`  import {Component} from '@angular/core';
    import {MatSliderModule} from '@angular/material/slider';

    /**
     * @title Slider with custom thumb label formatting.
     */
    @Component({
      selector: 'app-slider',
        imports: [MatSliderModule],
        templateUrl: './slider.component.html'
    })
    export class AppSliderComponent {
        constructor() {}

        formatLabel(value: number): string {
        if (value >= 1000) {
            return Math.round(value / 1000) + 'k';
        }

        return '{value}';
        }
    }
`,dt=`  import {Component} from '@angular/core';
    import {MatSliderModule} from '@angular/material/slider';

    /**
     * @title Basic slider
     */
    @Component({
      selector: 'app-slider',
        imports: [MatSliderModule],
        templateUrl: './slider.component.html'
    })
    export class AppSliderComponent {
        constructor() {}
    }
`;var pn=(()=>{class l{formatLabel(s){return s>=1e3?Math.round(s/1e3)+"k":`${s}`}constructor(){this.codeForSliderConfiguration=nn,this.codeForSliderConfigurationTs=mn,this.codeForSliderCustomThumbLabel=on,this.codeForSliderCustomThumbLabelTs=sn,this.codeForSliderBasic=rn,this.codeForSliderBasicTs=dt,this.codeForSliderRange=ln,this.codeForSliderRangeTs=dt,this.disabled=false,this.max=100,this.min=0,this.showTicks=false,this.step=1,this.thumbLabel=false,this.value=0;}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-slider"]],decls:113,vars:28,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"col-span-12","lg:col-span-3"],["appearance","outline",1,"w-full"],["matInput","","type","number",3,"ngModelChange","ngModel"],[1,"example-section"],["color","primary",3,"ngModelChange","ngModel"],[1,"p-6","rounded-md","bg-light-primary","mt-4"],[1,"text-base","font-semibold","mb-4"],["id","example-name-label",1,"font-semibold","text-sm"],[1,"font-medium","text-sm"],[1,"example-margin",3,"disabled","max","min","step","discrete","showTickMarks"],["matSliderThumb","",3,"ngModelChange","ngModel"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],[1,"col-span-12","lg:col-span-6"],["min","0","max","100000","step","1000","showTickMarks","","discrete","",3,"displayWith"],["matSliderThumb",""],["min","200","max","500"],["value","300","matSliderStartThumb",""],["value","400","matSliderEndThumb",""]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Slider"),nf()(),ya$2(4,"mat-card-content",3)(5,"div",4)(6,"div",5)(7,"app-code-view",6)(8,"h4",7),FN(9," Configuration "),nf(),ya$2(10,"div",8)(11,"div",4)(12,"div",9)(13,"mat-form-field",10)(14,"mat-label"),FN(15,"Value"),nf(),ya$2(16,"input",11),GD("ngModelChange",function(p){return jN(a.value,p)||(a.value=p),p}),nf(),t_(),nf()(),ya$2(17,"div",9)(18,"mat-form-field",10)(19,"mat-label"),FN(20,"Min value"),nf(),ya$2(21,"input",11),GD("ngModelChange",function(p){return jN(a.min,p)||(a.min=p),p}),nf(),t_(),nf()(),ya$2(22,"div",9)(23,"mat-form-field",10)(24,"mat-label"),FN(25,"Max value"),nf(),ya$2(26,"input",11),GD("ngModelChange",function(p){return jN(a.max,p)||(a.max=p),p}),nf(),t_(),nf()(),ya$2(27,"div",9)(28,"mat-form-field",10)(29,"mat-label"),FN(30,"Step size"),nf(),ya$2(31,"input",11),GD("ngModelChange",function(p){return jN(a.step,p)||(a.step=p),p}),nf(),t_(),nf()()(),ya$2(32,"section",12)(33,"mat-checkbox",13),GD("ngModelChange",function(p){return jN(a.showTicks,p)||(a.showTicks=p),p}),FN(34,"Show ticks"),nf(),t_(),nf(),ya$2(35,"section",12)(36,"mat-checkbox",13),GD("ngModelChange",function(p){return jN(a.thumbLabel,p)||(a.thumbLabel=p),p}),FN(37,"Show thumb label"),nf(),t_(),nf(),ya$2(38,"section",12)(39,"mat-checkbox",13),GD("ngModelChange",function(p){return jN(a.disabled,p)||(a.disabled=p),p}),FN(40,"Disabled"),nf(),t_(),nf(),ya$2(41,"div",14)(42,"h2",15),FN(43,"Result"),nf(),ya$2(44,"div")(45,"label",16),FN(46,"Value : "),nf(),ya$2(47,"label",17),FN(48),nf()(),ya$2(49,"mat-slider",18)(50,"input",19),GD("ngModelChange",function(p){return jN(a.value,p)||(a.value=p),p}),nf(),t_(),nf()()(),ya$2(51,"div",20)(52,"pre"),FN(53,"          "),cD(54,"code",21),FN(55,`
        `),nf()(),ya$2(56,"div",22)(57,"pre"),FN(58,"          "),cD(59,"code",23),FN(60,`
        `),nf()()()(),ya$2(61,"div",24)(62,"app-code-view",6)(63,"h4",7),FN(64," Custom thumb label "),nf(),ya$2(65,"div",8)(66,"mat-slider",25),cD(67,"input",26),nf()(),ya$2(68,"div",20)(69,"pre"),FN(70,"              "),cD(71,"code",21),FN(72,`
            `),nf()(),ya$2(73,"div",22)(74,"pre"),FN(75,"              "),cD(76,"code",23),FN(77,`
            `),nf()()()(),ya$2(78,"div",24)(79,"app-code-view",6)(80,"h4",7),FN(81," Basic "),nf(),ya$2(82,"div",8)(83,"mat-slider"),cD(84,"input",26),nf()(),ya$2(85,"div",20)(86,"pre"),FN(87,"              "),cD(88,"code",21),FN(89,`
            `),nf()(),ya$2(90,"div",22)(91,"pre"),FN(92,"              "),cD(93,"code",23),FN(94,`
            `),nf()()()(),ya$2(95,"div",24)(96,"app-code-view",6)(97,"h4",7),FN(98," Range slider "),nf(),ya$2(99,"div",8)(100,"mat-slider",27),cD(101,"input",28)(102,"input",29),nf()(),ya$2(103,"div",20)(104,"pre"),FN(105,"              "),cD(106,"code",21),FN(107,`
            `),nf()(),ya$2(108,"div",22)(109,"pre"),FN(110,"              "),cD(111,"code",23),FN(112,`
            `),nf()()()()()()()),m&2&&(sS(7),aD("isTitle",true),sS(9),$D("ngModel",a.value),r_(),sS(5),$D("ngModel",a.min),r_(),sS(5),$D("ngModel",a.max),r_(),sS(5),$D("ngModel",a.step),r_(),sS(2),$D("ngModel",a.showTicks),r_(),sS(3),$D("ngModel",a.thumbLabel),r_(),sS(3),$D("ngModel",a.disabled),r_(),sS(9),VD(a.value),sS(),aD("disabled",a.disabled)("max",a.max)("min",a.min)("step",a.step)("discrete",a.thumbLabel)("showTickMarks",a.showTicks),sS(),$D("ngModel",a.value),r_(),sS(4),aD("highlight",a.codeForSliderConfiguration),sS(5),aD("highlightAuto",a.codeForSliderConfigurationTs),sS(3),aD("isTitle",true),sS(4),aD("displayWith",a.formatLabel),sS(5),aD("highlight",a.codeForSliderCustomThumbLabel),sS(5),aD("highlightAuto",a.codeForSliderCustomThumbLabelTs),sS(3),aD("isTitle",true),sS(9),aD("highlight",a.codeForSliderBasic),sS(5),aD("highlightAuto",a.codeForSliderBasicTs),sS(3),aD("isTitle",true),sS(10),aD("highlight",a.codeForSliderRange),sS(5),aD("highlightAuto",a.codeForSliderRangeTs));},dependencies:[Ib,Eb,Db,Mb,$t,Oa$1,tr$1,eg,Jp,Vh,jo$1,Il,Dh,Al,Gn$1,nn$1,qa$1,Rc,Wa$1,zo$1,oe,he,le,_],encapsulation:2});}}return l})();var dn=`  <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 lg:col-span-4">
            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Message</mat-label>
              <input matInput value="Disco party!" #message />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-4">
            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Action</mat-label>
              <input matInput value="Dance" #action />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-4">
            <button mat-flat-button color="primary" (click)="openSnackBar(message.value, action.value)">
              Show snack-bar
            </button>
          </div>
        </div>
`,cn=`  <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 lg:col-span-4">
            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Snack bar duration (seconds)</mat-label>
              <input type="number" [(ngModel)]="durationInSeconds" matInput />
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-4">
            <button mat-flat-button color="accent" (click)="openCustomSnackBar()"
              aria-label="Show an example snack-bar">
              Pizza party
            </button>
          </div>
        </div>
`,un=`  <div class="grid grid-cols-12 gap-6">
          <div class="col-span-12 lg:col-span-4">
            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Horizontal position</mat-label>
              <mat-select [(value)]="horizontalPosition">
                <mat-option value="start">Start</mat-option>
                <mat-option value="center">Center</mat-option>
                <mat-option value="end">End</mat-option>
                <mat-option value="left">Left</mat-option>
                <mat-option value="right">Right</mat-option>
              </mat-select>
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-4">
            <mat-form-field appearance="outline" class="w-full">
              <mat-label>Vertical position</mat-label>
              <mat-select [(value)]="verticalPosition">
                <mat-option value="top">Top</mat-option>
                <mat-option value="bottom">Bottom</mat-option>
              </mat-select>
            </mat-form-field>
          </div>
          <div class="col-span-12 lg:col-span-4">
            <button mat-flat-button color="primary" (click)="openConfigSnackBar()"
              aria-label="Show an example snack-bar">
              Pool party!
            </button>
          </div>
        </div>
`;var gn=`  import {Component, inject} from '@angular/core';
    import {MatSnackBar} from '@angular/material/snack-bar';
    import {MatButtonModule} from '@angular/material/button';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Basic snack-bar
     */
      @Component({
        selector: 'app-snackbar',
        imports: [MatFormFieldModule, MatInputModule, MatButtonModule],
        templateUrl: './snackbar.component.html'
    })

    export class AppSnackbarComponent {
        constructor() {}

        private _snackBar = inject(MatSnackBar);

        openSnackBar(message: string, action: string) {
            this._snackBar.open(message, action);
        }
    }
`,hn=`  import {Component, inject} from '@angular/core';
    import {MatSnackBar} from '@angular/material/snack-bar';
    import {MatButtonModule} from '@angular/material/button';
    import {MatInputModule} from '@angular/material/input';
    import {FormsModule} from '@angular/forms';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Snack-bar with a custom component
     */
      @Component({
        selector: 'app-snackbar',
        imports: [MatFormFieldModule, FormsModule, MatInputModule, MatButtonModule],
        templateUrl: './snackbar.component.html'
    })

    export class AppSnackbarComponent {
        constructor() {}

        private _snackBar = inject(MatSnackBar);

        durationInSeconds = 5;

        openSnackBar() {
            this._snackBar.openFromComponent(PizzaPartyComponent, {
            duration: this.durationInSeconds * 1000,
            });
        }
    }

    @Component({
        selector: 'app-custom-snackbar',
        templateUrl: 'snackbar-custom.component.html',
        styles: [
            
          .example-pizza-party {
            color: hotpink;
          }
        ,
        ],
        standalone: false
    })
    export class PizzaPartyComponent {}
`,bn=`  import {Component, inject} from '@angular/core';
    import {
    MatSnackBar,
    MatSnackBarHorizontalPosition,
    MatSnackBarVerticalPosition,
    } from '@angular/material/snack-bar';
    import {MatButtonModule} from '@angular/material/button';
    import {MatSelectModule} from '@angular/material/select';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Snack-bar with configurable position
     */
      @Component({
        selector: 'app-snackbar',
        imports: [MatFormFieldModule, MatSelectModule, MatButtonModule],
        templateUrl: './snackbar.component.html'
    })

    export class AppSnackbarComponent {
        constructor() {}

        private _snackBar = inject(MatSnackBar);

        horizontalPosition: MatSnackBarHorizontalPosition = 'start';
        verticalPosition: MatSnackBarVerticalPosition = 'bottom';

        openSnackBar() {
            this._snackBar.open('Cannonball!!', 'Splash', {
            horizontalPosition: this.horizontalPosition,
            verticalPosition: this.verticalPosition,
            });
        }
    }
`;var Lo=(()=>{class l{static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-custom-snackbar"]],standalone:false,decls:2,vars:0,template:function(m,a){m&1&&(ya$2(0,"span"),FN(1," Pizza party!!! \u{1F355} "),nf());},styles:[".example-pizza-party[_ngcontent-%COMP%]{color:#ff69b4}"]});}}return l})(),Sn=(()=>{class l{constructor(s){this._snackBar=s,this.codeForSnackbarBasic=dn,this.codeForSnackbarBasicTs=gn,this.codeForSnackbarCustomComponent=cn,this.codeForSnackbarCustomComponentTs=hn,this.codeForSnackbarConfigurable=un,this.codeForSnackbarConfigurableTs=bn,this.durationInSeconds=5,this.horizontalPosition="start",this.verticalPosition="bottom";}openSnackBar(s,m){this._snackBar.open(s,m);}openCustomSnackBar(){this._snackBar.openFromComponent(Lo,{duration:this.durationInSeconds*1e3});}openConfigSnackBar(){this._snackBar.open("Cannonball!!","Splash",{horizontalPosition:this.horizontalPosition,verticalPosition:this.verticalPosition});}static{this.\u0275fac=function(m){return new(m||l)(W(Xl))};}static{this.\u0275cmp=$_({type:l,selectors:[["app-snackbar"]],decls:100,vars:12,consts:[["message",""],["action",""],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-4"],["appearance","outline",1,"w-full"],["matInput","","value","Disco party!"],["matInput","","value","Dance"],["mat-flat-button","","color","primary",3,"click"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["type","number","matInput","",3,"ngModelChange","ngModel"],["mat-flat-button","","color","accent","aria-label","Show an example snack-bar",3,"click"],[3,"valueChange","value"],["value","start"],["value","center"],["value","end"],["value","left"],["value","right"],["value","top"],["value","bottom"],["mat-flat-button","","color","primary","aria-label","Show an example snack-bar",3,"click"]],template:function(m,a){if(m&1){let d=QM();ya$2(0,"mat-card",2)(1,"div",3)(2,"mat-card-title",4),FN(3,"Snackbar"),nf()(),ya$2(4,"mat-card-content",5)(5,"app-code-view",6)(6,"h4",7),FN(7," Basic "),nf(),ya$2(8,"div",8)(9,"div",9)(10,"div",10)(11,"mat-form-field",11)(12,"mat-label"),FN(13,"Message"),nf(),cD(14,"input",12,0),nf()(),ya$2(16,"div",10)(17,"mat-form-field",11)(18,"mat-label"),FN(19,"Action"),nf(),cD(20,"input",13,1),nf()(),ya$2(22,"div",10)(23,"button",14),mD("click",function(){kh(d);let x=dN(15),ot=dN(21);return Ph$1(a.openSnackBar(x.value,ot.value))}),FN(24," Show snack-bar "),nf()()()(),ya$2(25,"div",15)(26,"pre"),FN(27,"          "),cD(28,"code",16),FN(29,`
        `),nf()(),ya$2(30,"div",17)(31,"pre"),FN(32,"          "),cD(33,"code",18),FN(34,`
        `),nf()()(),ya$2(35,"app-code-view",6)(36,"h4",7),FN(37," Custom Component "),nf(),ya$2(38,"div",8)(39,"div",9)(40,"div",10)(41,"mat-form-field",11)(42,"mat-label"),FN(43,"Snack bar duration (seconds)"),nf(),ya$2(44,"input",19),GD("ngModelChange",function(x){return kh(d),jN(a.durationInSeconds,x)||(a.durationInSeconds=x),Ph$1(x)}),nf(),t_(),nf()(),ya$2(45,"div",10)(46,"button",20),mD("click",function(){return a.openCustomSnackBar()}),FN(47," Pizza party "),nf()()()(),ya$2(48,"div",15)(49,"pre"),FN(50,"          "),cD(51,"code",16),FN(52,`
        `),nf()(),ya$2(53,"div",17)(54,"pre"),FN(55,"          "),cD(56,"code",18),FN(57,`
        `),nf()()(),ya$2(58,"app-code-view",6)(59,"h4",7),FN(60," Configurable "),nf(),ya$2(61,"div",8)(62,"div",9)(63,"div",10)(64,"mat-form-field",11)(65,"mat-label"),FN(66,"Horizontal position"),nf(),ya$2(67,"mat-select",21),GD("valueChange",function(x){return kh(d),jN(a.horizontalPosition,x)||(a.horizontalPosition=x),Ph$1(x)}),ya$2(68,"mat-option",22),FN(69,"Start"),nf(),ya$2(70,"mat-option",23),FN(71,"Center"),nf(),ya$2(72,"mat-option",24),FN(73,"End"),nf(),ya$2(74,"mat-option",25),FN(75,"Left"),nf(),ya$2(76,"mat-option",26),FN(77,"Right"),nf()()()(),ya$2(78,"div",10)(79,"mat-form-field",11)(80,"mat-label"),FN(81,"Vertical position"),nf(),ya$2(82,"mat-select",21),GD("valueChange",function(x){return kh(d),jN(a.verticalPosition,x)||(a.verticalPosition=x),Ph$1(x)}),ya$2(83,"mat-option",27),FN(84,"Top"),nf(),ya$2(85,"mat-option",28),FN(86,"Bottom"),nf()()()(),ya$2(87,"div",10)(88,"button",29),mD("click",function(){return a.openConfigSnackBar()}),FN(89," Pool party! "),nf()()()(),ya$2(90,"div",15)(91,"pre"),FN(92,"          "),cD(93,"code",16),FN(94,`
        `),nf()(),ya$2(95,"div",17)(96,"pre"),FN(97,"          "),cD(98,"code",18),FN(99,`
        `),nf()()()()();}m&2&&(sS(5),aD("isTitle",true),sS(23),aD("highlight",a.codeForSnackbarBasic),sS(5),aD("highlightAuto",a.codeForSnackbarBasicTs),sS(2),aD("isTitle",true),sS(9),$D("ngModel",a.durationInSeconds),r_(),sS(7),aD("highlight",a.codeForSnackbarCustomComponent),sS(5),aD("highlightAuto",a.codeForSnackbarCustomComponentTs),sS(2),aD("isTitle",true),sS(9),$D("value",a.horizontalPosition),sS(15),$D("value",a.verticalPosition),sS(11),aD("highlight",a.codeForSnackbarConfigurable),sS(5),aD("highlightAuto",a.codeForSnackbarConfigurableTs));},dependencies:[$t,Oa$1,tr$1,Vh,jo$1,Il,Dh,Al,eg,Jp,Qf,Kf,pb,fb,An$1,Ib,Eb,Db,Mb,oe,he,le,_],encapsulation:2});}}return l})();var fn=`  <mat-tab-group mat-stretch-tabs="false" mat-align-tabs="start">
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,vn=`  <mat-tab-group mat-stretch-tabs="false" mat-align-tabs="center">
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,Tn=`  <mat-tab-group mat-stretch-tabs="false" mat-align-tabs="end">
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,_n=`  <mat-tab-group mat-stretch-tabs="false" mat-align-tabs="start" animationDuration="0ms">
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,Mn=`  <mat-tab-group mat-stretch-tabs="false" mat-align-tabs="start" animationDuration="2000ms">
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,xn=`  <mat-tab-group>
              <mat-tab label="Item One">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab label="Item Two">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab label="Item Three">
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,Cn=`  <mat-tab-group>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item One
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Two
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Three
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,En=`  <mat-tab-group>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,In=`  <mat-tab-group headerPosition="below">
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item One
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Two
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Three
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 3
                </div>
              </mat-tab>
            </mat-tab-group>
`,yn=`  <mat-tab-group headerPosition="below">
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 3
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="file-description" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 4
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="archive" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 5
                </div>
              </mat-tab>
            </mat-tab-group>
`,An=`  <mat-tab-group headerPosition="below">
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 3
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="file-description" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 4
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="archive" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mb-3">
                  Content 5
                </div>
              </mat-tab>
            </mat-tab-group>
`,Pn=`  <mat-tab-group fitInkBarToContent>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="file-description" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 4
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="archive" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 5
                </div>
              </mat-tab>
            </mat-tab-group>
`,wn=`  <mat-tab-group>
              <mat-tab label="Item One">
                <ng-template matTabContent>
                  <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                    Content 1 - Loaded: {{ getTimeLoaded(1) | date : "medium" }}
                  </div>
                </ng-template>
              </mat-tab>
              <mat-tab label="Item Two">
                <ng-template matTabContent>
                  <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                    Content 2 - Loaded: {{ getTimeLoaded(2) | date : "medium" }}
                  </div>
                </ng-template>
              </mat-tab>
              <mat-tab label="Item Three">
                <ng-template matTabContent>
                  <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                    Content 3 - Loaded: {{ getTimeLoaded(3) | date : "medium" }}
                  </div>
                </ng-template>
              </mat-tab>
            </mat-tab-group>
`,Dn=`  <mat-tab-group>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item One
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 1
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Two
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 2
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Three
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 3
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Four
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 4
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Five
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 5
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Six
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 6
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="phone" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Seven
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 7
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="heart" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Eight
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 8
                </div>
              </mat-tab>
              <mat-tab>
                <ng-template mat-tab-label>
                  <div class="flex items-center">
                    <mat-icon>
                      <i-tabler name="user" class="size-5! me-2"></i-tabler>
                    </mat-icon>
                  </div>
                  Item Nine
                </ng-template>
                <div class="bg-light-primary text-sm p-4 rounded-md mt-3">
                  Content 9
                </div>
              </mat-tab>
            </mat-tab-group>
`,Ln=`  <nav mat-tab-nav-bar [backgroundColor]="background" [tabPanel]="tabPanel">
              @for(link of links; track link) {
              <a mat-tab-link (click)="activeLink = link" [active]="activeLink == link">
                {{ link }}
              </a>
              }

              <a mat-tab-link disabled>Disabled Link</a>
            </nav>
            <mat-tab-nav-panel #tabPanel></mat-tab-nav-panel>
            <div class="mt-3">
              <button mat-flat-button color="primary" (click)="toggleBackground()">
                Toggle background
              </button>
              <button mat-flat-button color="accent" (click)="addLink()" class="ms-2">
                Add link
              </button>
            </div>
`;var $=`  import {Component} from '@angular/core';
    import {MatTabsModule} from '@angular/material/tabs';

    /**
     * @title Basic tabs
     */
    @Component({
        selector: 'app-tabs',
        imports: [MatTabsModule],
        templateUrl: './tabs.component.html'
    })

    export class AppTabsComponent {
        constructor() {}
    }
`,Nn=`  import {Component} from '@angular/core';
    import {MatTabsModule} from '@angular/material/tabs';

    /**
     * @title background tabs
     */
    @Component({
        selector: 'app-tabs',
        imports: [MatTabsModule],
        templateUrl: './tabs.component.html'
    })

    export class AppTabsComponent {
        constructor() {}

        links = ['Item One', 'Item Second', 'Item Third'];
          activeLink = this.links[0];
          background: ThemePalette = undefined;
        
          toggleBackground() {
            this.background = this.background ? undefined : 'primary';
          }
        
          addLink() {
            this.links.push('Link {this.links.length + 1}');
          }
    }
`,Fn=`  import {Component} from '@angular/core';
    import {DatePipe} from '@angular/common';
    import {MatTabsModule} from '@angular/material/tabs';

    /**
     * @title background tabs
     */
    @Component({
        selector: 'app-tabs',
        imports: [MatTabsModule, DatePipe],
        templateUrl: './tabs.component.html'
    })

    export class AppTabsComponent {
        constructor() {}

        tabLoadTimes: Date[] = [];

    getTimeLoaded(index: number) {
        if (!this.tabLoadTimes[index]) {
        this.tabLoadTimes[index] = new Date();
        }

        return this.tabLoadTimes[index];
    }
        }
`,Bn=`  import {Component} from '@angular/core';
    import {MatTabsModule} from '@angular/material/tabs';

    /**
     * @title Paginated tabs
     */
    @Component({
        selector: 'app-tabs',
        imports: [MatTabsModule],
        templateUrl: './tabs.component.html'
    })

    export class AppTabsComponent {
        constructor() {}

        lotsOfTabs = new Array(30).fill(0).map((_, index) => 'Tab {index}');
        
    }
`,kn=`  import {Component} from '@angular/core';
    import {MatTabsModule} from '@angular/material/tabs';

    /**
     * @title Navbar Background tabs
     */
    @Component({
        selector: 'app-tabs',
        imports: [MatTabsModule],
        templateUrl: './tabs.component.html'
    })

    export class AppTabsComponent {
        constructor() {}

        // background
          links = ['Item One', 'Item Second', 'Item Third'];
          activeLink = this.links[0];
          background: ThemePalette = undefined;
        
          toggleBackground() {
            this.background = this.background ? undefined : 'primary';
          }
        
          addLink() {
            this.links.push('Link {this.links.length + 1}');
          }
        
    }
`;function No(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item One "));}function Fo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Two "));}function Bo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Three "));}function ko(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()());}function Oo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()());}function Ro(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()());}function Ho(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item One "));}function Go(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Two "));}function Wo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Three "));}function Vo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()());}function Uo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()());}function zo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()());}function jo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",39),nf()());}function Ko(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",40),nf()());}function Xo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item One "));}function Qo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Two "));}function qo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Three "));}function Yo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()());}function Jo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()());}function Zo(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()());}function $o(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",39),nf()());}function er(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",40),nf()());}function tr(l,c){if(l&1&&(ya$2(0,"div",12),FN(1),sA(2,"date"),nf()),l&2){let s=rN();sS(),uf(" Content 1 - Loaded: ",uA(2,1,s.getTimeLoaded(1),"medium")," ");}}function ir(l,c){if(l&1&&(ya$2(0,"div",12),FN(1),sA(2,"date"),nf()),l&2){let s=rN();sS(),uf(" Content 2 - Loaded: ",uA(2,1,s.getTimeLoaded(2),"medium")," ");}}function ar(l,c){if(l&1&&(ya$2(0,"div",12),FN(1),sA(2,"date"),nf()),l&2){let s=rN();sS(),uf(" Content 3 - Loaded: ",uA(2,1,s.getTimeLoaded(3),"medium")," ");}}function nr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item One "));}function or(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Two "));}function rr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Three "));}function lr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item Four "));}function mr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Five "));}function sr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Six "));}function pr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",36),nf()(),FN(3," Item Seven "));}function dr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",37),nf()(),FN(3," Item Eight "));}function cr(l,c){l&1&&(ya$2(0,"div",35)(1,"mat-icon"),cD(2,"i-tabler",38),nf()(),FN(3," Item Nine "));}function ur(l,c){if(l&1){let s=QM();ya$2(0,"a",41),mD("click",function(){let a=kh(s).$implicit,d=rN();return Ph$1(d.activeLink=a)}),FN(1),nf();}if(l&2){let s=c.$implicit,m=rN();aD("active",m.activeLink==s),sS(),uf(" ",s," ");}}var On=(()=>{class l{constructor(){this.codeForTabsBasic=fn,this.codeForTabsBasicTs=$,this.codeForTabsCenterAlign=vn,this.codeForTabsCenterAlignTs=$,this.codeForTabsRightAlign=Tn,this.codeForTabsRightAlignTs=$,this.codeForTabsNoAnimation=_n,this.codeForTabsNoAnimationTs=$,this.codeForTabsSlowAnimation=Mn,this.codeForTabsSlowAnimationTs=$,this.codeForTabsGroup=xn,this.codeForTabsGroupTs=$,this.codeForTabsCusomLabel=Cn,this.codeForTabsCusomLabelTs=$,this.codeForTabsIcon=En,this.codeForTabsIconTs=$,this.codeForTabsPosition=In,this.codeForTabsPositionTs=$,this.codeForTabsPositionWithIcon=yn,this.codeForTabsPositionWithIconTs=$,this.codeForTabsBackground=An,this.codeForTabsBackgroundTs=Nn,this.codeForTabsFitToBarContent=Pn,this.codeForTabsFitToBarContentTs=$,this.codeForTabsContentLoadedLazily=wn,this.codeForTabsContentLoadedLazilyTs=Fn,this.codeForTabsPaginated=Dn,this.codeForTabsPaginatedTs=Bn,this.codeForTabsNavbarBackground=Ln,this.codeForTabsNavbarBackgroundTs=kn,this.tabLoadTimes=[],this.links=["Item One","Item Second","Item Third"],this.activeLink=this.links[0],this.background=void 0;}getTimeLoaded(s){return this.tabLoadTimes[s]||(this.tabLoadTimes[s]=new Date),this.tabLoadTimes[s]}toggleBackground(){this.background=this.background?void 0:"primary";}addLink(){this.links.push(`Link ${this.links.length+1}`);}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-tabs"]],decls:441,vars:47,consts:[["tabPanel",""],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["mat-stretch-tabs","false","mat-align-tabs","start"],["label","Item One"],[1,"bg-light-primary","text-sm","p-4","rounded-md","mt-3"],["label","Item Two"],["label","Item Three"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-stretch-tabs","false","mat-align-tabs","center"],["mat-stretch-tabs","false","mat-align-tabs","end"],["mat-stretch-tabs","false","mat-align-tabs","start","animationDuration","0ms"],["mat-stretch-tabs","false","mat-align-tabs","start","animationDuration","2000ms"],["mat-tab-label",""],["headerPosition","below"],[1,"bg-light-primary","text-sm","p-4","rounded-md","mb-3"],["backgroundColor","primary"],["fitInkBarToContent",""],["matTabContent",""],["mat-tab-nav-bar","",3,"backgroundColor","tabPanel"],["mat-tab-link","",3,"active"],["mat-tab-link","","disabled",""],[1,"mt-3"],["mat-flat-button","","color","primary",3,"click"],["mat-flat-button","","color","accent",1,"ms-2",3,"click"],[1,"flex","items-center"],["name","phone",1,"size-5!","me-2"],["name","heart",1,"size-5!","me-2"],["name","user",1,"size-5!","me-2"],["name","file-description",1,"size-5!","me-2"],["name","archive",1,"size-5!","me-2"],["mat-tab-link","",3,"click","active"]],template:function(m,a){if(m&1&&(ya$2(0,"mat-card",1)(1,"div",2)(2,"mat-card-title",3),FN(3,"Tabs"),nf()(),ya$2(4,"mat-card-content",4)(5,"div",5)(6,"div",6)(7,"app-code-view",7)(8,"h4",8),FN(9," Basic "),nf(),ya$2(10,"div",9)(11,"mat-tab-group",10)(12,"mat-tab",11)(13,"div",12),FN(14," Content 1 "),nf()(),ya$2(15,"mat-tab",13)(16,"div",12),FN(17," Content 2 "),nf()(),ya$2(18,"mat-tab",14)(19,"div",12),FN(20," Content 3 "),nf()()()(),ya$2(21,"div",15)(22,"pre"),FN(23,"              "),cD(24,"code",16),FN(25,`
            `),nf()(),ya$2(26,"div",17)(27,"pre"),FN(28,"              "),cD(29,"code",18),FN(30,`
            `),nf()()()(),ya$2(31,"div",6)(32,"app-code-view",7)(33,"h4",8),FN(34," Center Align "),nf(),ya$2(35,"div",9)(36,"mat-tab-group",19)(37,"mat-tab",11)(38,"div",12),FN(39," Content 1 "),nf()(),ya$2(40,"mat-tab",13)(41,"div",12),FN(42," Content 2 "),nf()(),ya$2(43,"mat-tab",14)(44,"div",12),FN(45," Content 3 "),nf()()()(),ya$2(46,"div",15)(47,"pre"),FN(48,"              "),cD(49,"code",16),FN(50,`
            `),nf()(),ya$2(51,"div",17)(52,"pre"),FN(53,"              "),cD(54,"code",18),FN(55,`
            `),nf()()()(),ya$2(56,"div",6)(57,"app-code-view",7)(58,"h4",8),FN(59," Right Align "),nf(),ya$2(60,"div",9)(61,"mat-tab-group",20)(62,"mat-tab",11)(63,"div",12),FN(64," Content 1 "),nf()(),ya$2(65,"mat-tab",13)(66,"div",12),FN(67," Content 2 "),nf()(),ya$2(68,"mat-tab",14)(69,"div",12),FN(70," Content 3 "),nf()()()(),ya$2(71,"div",15)(72,"pre"),FN(73,"              "),cD(74,"code",16),FN(75,`
            `),nf()(),ya$2(76,"div",17)(77,"pre"),FN(78,"              "),cD(79,"code",18),FN(80,`
            `),nf()()()(),ya$2(81,"div",6)(82,"app-code-view",7)(83,"h4",8),FN(84," No Animation "),nf(),ya$2(85,"div",9)(86,"mat-tab-group",21)(87,"mat-tab",11)(88,"div",12),FN(89," Content 1 "),nf()(),ya$2(90,"mat-tab",13)(91,"div",12),FN(92," Content 2 "),nf()(),ya$2(93,"mat-tab",14)(94,"div",12),FN(95," Content 3 "),nf()()()(),ya$2(96,"div",15)(97,"pre"),FN(98,"              "),cD(99,"code",16),FN(100,`
            `),nf()(),ya$2(101,"div",17)(102,"pre"),FN(103,"              "),cD(104,"code",18),FN(105,`
            `),nf()()()(),ya$2(106,"div",6)(107,"app-code-view",7)(108,"h4",8),FN(109," Slow Animation "),nf(),ya$2(110,"div",9)(111,"mat-tab-group",22)(112,"mat-tab",11)(113,"div",12),FN(114," Content 1 "),nf()(),ya$2(115,"mat-tab",13)(116,"div",12),FN(117," Content 2 "),nf()(),ya$2(118,"mat-tab",14)(119,"div",12),FN(120," Content 3 "),nf()()()(),ya$2(121,"div",15)(122,"pre"),FN(123,"              "),cD(124,"code",16),FN(125,`
            `),nf()(),ya$2(126,"div",17)(127,"pre"),FN(128,"              "),cD(129,"code",18),FN(130,`
            `),nf()()()(),ya$2(131,"div",6)(132,"app-code-view",7)(133,"h4",8),FN(134," Tab Group "),nf(),ya$2(135,"div",9)(136,"mat-tab-group")(137,"mat-tab",11)(138,"div",12),FN(139," Content 1 "),nf()(),ya$2(140,"mat-tab",13)(141,"div",12),FN(142," Content 2 "),nf()(),ya$2(143,"mat-tab",14)(144,"div",12),FN(145," Content 3 "),nf()()()(),ya$2(146,"div",15)(147,"pre"),FN(148,"              "),cD(149,"code",16),FN(150,`
            `),nf()(),ya$2(151,"div",17)(152,"pre"),FN(153,"              "),cD(154,"code",18),FN(155,`
            `),nf()()()(),ya$2(156,"div",6)(157,"app-code-view",7)(158,"h4",8),FN(159," Cusom Label "),nf(),ya$2(160,"div",9)(161,"mat-tab-group")(162,"mat-tab"),Yv(163,No,4,0,"ng-template",23),ya$2(164,"div",12),FN(165," Content 1 "),nf()(),ya$2(166,"mat-tab"),Yv(167,Fo,4,0,"ng-template",23),ya$2(168,"div",12),FN(169," Content 2 "),nf()(),ya$2(170,"mat-tab"),Yv(171,Bo,4,0,"ng-template",23),ya$2(172,"div",12),FN(173," Content 3 "),nf()()()(),ya$2(174,"div",15)(175,"pre"),FN(176,"              "),cD(177,"code",16),FN(178,`
            `),nf()(),ya$2(179,"div",17)(180,"pre"),FN(181,"              "),cD(182,"code",18),FN(183,`
            `),nf()()()(),ya$2(184,"div",6)(185,"app-code-view",7)(186,"h4",8),FN(187," Icon "),nf(),ya$2(188,"div",9)(189,"mat-tab-group")(190,"mat-tab"),Yv(191,ko,3,0,"ng-template",23),ya$2(192,"div",12),FN(193," Content 1 "),nf()(),ya$2(194,"mat-tab"),Yv(195,Oo,3,0,"ng-template",23),ya$2(196,"div",12),FN(197," Content 2 "),nf()(),ya$2(198,"mat-tab"),Yv(199,Ro,3,0,"ng-template",23),ya$2(200,"div",12),FN(201," Content 3 "),nf()()()(),ya$2(202,"div",15)(203,"pre"),FN(204,"              "),cD(205,"code",16),FN(206,`
            `),nf()(),ya$2(207,"div",17)(208,"pre"),FN(209,"              "),cD(210,"code",18),FN(211,`
            `),nf()()()(),ya$2(212,"div",6)(213,"app-code-view",7)(214,"h4",8),FN(215," Position "),nf(),ya$2(216,"div",9)(217,"mat-tab-group",24)(218,"mat-tab"),Yv(219,Ho,4,0,"ng-template",23),ya$2(220,"div",25),FN(221," Content 1 "),nf()(),ya$2(222,"mat-tab"),Yv(223,Go,4,0,"ng-template",23),ya$2(224,"div",25),FN(225," Content 2 "),nf()(),ya$2(226,"mat-tab"),Yv(227,Wo,4,0,"ng-template",23),ya$2(228,"div",25),FN(229," Content 3 "),nf()()()(),ya$2(230,"div",15)(231,"pre"),FN(232,"              "),cD(233,"code",16),FN(234,`
            `),nf()(),ya$2(235,"div",17)(236,"pre"),FN(237,"              "),cD(238,"code",18),FN(239,`
            `),nf()()()(),ya$2(240,"div",6)(241,"app-code-view",7)(242,"h4",8),FN(243," Position with Icons "),nf(),ya$2(244,"div",9)(245,"mat-tab-group",24)(246,"mat-tab"),Yv(247,Vo,3,0,"ng-template",23),ya$2(248,"div",25),FN(249," Content 1 "),nf()(),ya$2(250,"mat-tab"),Yv(251,Uo,3,0,"ng-template",23),ya$2(252,"div",25),FN(253," Content 2 "),nf()(),ya$2(254,"mat-tab"),Yv(255,zo,3,0,"ng-template",23),ya$2(256,"div",25),FN(257," Content 3 "),nf()(),ya$2(258,"mat-tab"),Yv(259,jo,3,0,"ng-template",23),ya$2(260,"div",25),FN(261," Content 4 "),nf()(),ya$2(262,"mat-tab"),Yv(263,Ko,3,0,"ng-template",23),ya$2(264,"div",25),FN(265," Content 5 "),nf()()()(),ya$2(266,"div",15)(267,"pre"),FN(268,"              "),cD(269,"code",16),FN(270,`
            `),nf()(),ya$2(271,"div",17)(272,"pre"),FN(273,"              "),cD(274,"code",18),FN(275,`
            `),nf()()()(),ya$2(276,"div",6)(277,"app-code-view",7)(278,"h4",8),FN(279," Background "),nf(),ya$2(280,"div",9)(281,"mat-tab-group",26)(282,"mat-tab"),Yv(283,Xo,4,0,"ng-template",23),ya$2(284,"div",12),FN(285," Content 1 "),nf()(),ya$2(286,"mat-tab"),Yv(287,Qo,4,0,"ng-template",23),ya$2(288,"div",12),FN(289," Content 2 "),nf()(),ya$2(290,"mat-tab"),Yv(291,qo,4,0,"ng-template",23),ya$2(292,"div",12),FN(293," Content 3 "),nf()()()(),ya$2(294,"div",15)(295,"pre"),FN(296,"              "),cD(297,"code",16),FN(298,`
            `),nf()(),ya$2(299,"div",17)(300,"pre"),FN(301,"              "),cD(302,"code",18),FN(303,`
            `),nf()()()(),ya$2(304,"div",6)(305,"app-code-view",7)(306,"h4",8),FN(307," Fit to Bar Content "),nf(),ya$2(308,"div",9)(309,"mat-tab-group",27)(310,"mat-tab"),Yv(311,Yo,3,0,"ng-template",23),ya$2(312,"div",12),FN(313," Content 1 "),nf()(),ya$2(314,"mat-tab"),Yv(315,Jo,3,0,"ng-template",23),ya$2(316,"div",12),FN(317," Content 2 "),nf()(),ya$2(318,"mat-tab"),Yv(319,Zo,3,0,"ng-template",23),ya$2(320,"div",12),FN(321," Content 3 "),nf()(),ya$2(322,"mat-tab"),Yv(323,$o,3,0,"ng-template",23),ya$2(324,"div",12),FN(325," Content 4 "),nf()(),ya$2(326,"mat-tab"),Yv(327,er,3,0,"ng-template",23),ya$2(328,"div",12),FN(329," Content 5 "),nf()()()(),ya$2(330,"div",15)(331,"pre"),FN(332,"              "),cD(333,"code",16),FN(334,`
            `),nf()(),ya$2(335,"div",17)(336,"pre"),FN(337,"              "),cD(338,"code",18),FN(339,`
            `),nf()()()(),ya$2(340,"div",6)(341,"app-code-view",7)(342,"h4",8),FN(343," Tab Content loaded lazily "),nf(),ya$2(344,"div",9)(345,"mat-tab-group")(346,"mat-tab",11),Yv(347,tr,3,4,"ng-template",28),nf(),ya$2(348,"mat-tab",13),Yv(349,ir,3,4,"ng-template",28),nf(),ya$2(350,"mat-tab",14),Yv(351,ar,3,4,"ng-template",28),nf()()(),ya$2(352,"div",15)(353,"pre"),FN(354,"              "),cD(355,"code",16),FN(356,`
            `),nf()(),ya$2(357,"div",17)(358,"pre"),FN(359,"              "),cD(360,"code",18),FN(361,`
            `),nf()()()(),ya$2(362,"div",6)(363,"app-code-view",7)(364,"h4",8),FN(365," Paginated tabs "),nf(),ya$2(366,"div",9)(367,"mat-tab-group")(368,"mat-tab"),Yv(369,nr,4,0,"ng-template",23),ya$2(370,"div",12),FN(371," Content 1 "),nf()(),ya$2(372,"mat-tab"),Yv(373,or,4,0,"ng-template",23),ya$2(374,"div",12),FN(375," Content 2 "),nf()(),ya$2(376,"mat-tab"),Yv(377,rr,4,0,"ng-template",23),ya$2(378,"div",12),FN(379," Content 3 "),nf()(),ya$2(380,"mat-tab"),Yv(381,lr,4,0,"ng-template",23),ya$2(382,"div",12),FN(383," Content 4 "),nf()(),ya$2(384,"mat-tab"),Yv(385,mr,4,0,"ng-template",23),ya$2(386,"div",12),FN(387," Content 5 "),nf()(),ya$2(388,"mat-tab"),Yv(389,sr,4,0,"ng-template",23),ya$2(390,"div",12),FN(391," Content 6 "),nf()(),ya$2(392,"mat-tab"),Yv(393,pr,4,0,"ng-template",23),ya$2(394,"div",12),FN(395," Content 7 "),nf()(),ya$2(396,"mat-tab"),Yv(397,dr,4,0,"ng-template",23),ya$2(398,"div",12),FN(399," Content 8 "),nf()(),ya$2(400,"mat-tab"),Yv(401,cr,4,0,"ng-template",23),ya$2(402,"div",12),FN(403," Content 9 "),nf()()()(),ya$2(404,"div",15)(405,"pre"),FN(406,"              "),cD(407,"code",16),FN(408,`
            `),nf()(),ya$2(409,"div",17)(410,"pre"),FN(411,"              "),cD(412,"code",18),FN(413,`
            `),nf()()()(),ya$2(414,"div",6)(415,"app-code-view",7)(416,"h4",8),FN(417," Tab Navbar Background "),nf(),ya$2(418,"div",9)(419,"nav",29),UM(420,ur,2,2,"a",30,HM),ya$2(422,"a",31),FN(423,"Disabled Link"),nf()(),cD(424,"mat-tab-nav-panel",null,0),ya$2(426,"div",32)(427,"button",33),mD("click",function(){return a.toggleBackground()}),FN(428," Toggle background "),nf(),ya$2(429,"button",34),mD("click",function(){return a.addLink()}),FN(430," Add link "),nf()()(),ya$2(431,"div",15)(432,"pre"),FN(433,"              "),cD(434,"code",16),FN(435,`
            `),nf()(),ya$2(436,"div",17)(437,"pre"),FN(438,"              "),cD(439,"code",18),FN(440,`
            `),nf()()()()()()()),m&2){let d=dN(425);sS(7),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsBasic),sS(5),aD("highlightAuto",a.codeForTabsBasicTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsCenterAlign),sS(5),aD("highlightAuto",a.codeForTabsCenterAlignTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsRightAlign),sS(5),aD("highlightAuto",a.codeForTabsRightAlignTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsNoAnimation),sS(5),aD("highlightAuto",a.codeForTabsNoAnimationTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsSlowAnimation),sS(5),aD("highlightAuto",a.codeForTabsSlowAnimationTs),sS(3),aD("isTitle",true),sS(17),aD("highlight",a.codeForTabsGroup),sS(5),aD("highlightAuto",a.codeForTabsGroupTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",a.codeForTabsCusomLabel),sS(5),aD("highlightAuto",a.codeForTabsCusomLabelTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",a.codeForTabsIcon),sS(5),aD("highlightAuto",a.codeForTabsIconTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",a.codeForTabsPosition),sS(5),aD("highlightAuto",a.codeForTabsPositionTs),sS(3),aD("isTitle",true),sS(28),aD("highlight",a.codeForTabsPositionWithIcon),sS(5),aD("highlightAuto",a.codeForTabsPositionWithIconTs),sS(3),aD("isTitle",true),sS(20),aD("highlight",a.codeForTabsBackground),sS(5),aD("highlightAuto",a.codeForTabsBackgroundTs),sS(3),aD("isTitle",true),sS(28),aD("highlight",a.codeForTabsFitToBarContent),sS(5),aD("highlightAuto",a.codeForTabsFitToBarContentTs),sS(3),aD("isTitle",true),sS(14),aD("highlight",a.codeForTabsContentLoadedLazily),sS(5),aD("highlightAuto",a.codeForTabsContentLoadedLazilyTs),sS(3),aD("isTitle",true),sS(44),aD("highlight",a.codeForTabsPaginated),sS(5),aD("highlightAuto",a.codeForTabsPaginatedTs),sS(3),aD("isTitle",true),sS(4),aD("backgroundColor",a.background)("tabPanel",d),sS(),$M(a.links),sS(14),aD("highlight",a.codeForTabsNavbarBackground),sS(5),aD("highlightAuto",a.codeForTabsNavbarBackgroundTs);}},dependencies:[Ya$1,Cn$1,Tn$1,wn$1,Xa$2,Sn$1,Ka$1,Rn$1,Ib,Eb,Db,Mb,ya$1,ka$1,S,Qf,Kf,oe,he,le,_,Ex],encapsulation:2});}}return l})();var Rn=`  <mat-toolbar>
          <button matIconButton class="example-icon" aria-label="Example icon-button with menu icon">
            <mat-icon>menu</mat-icon>
          </button>
          <span>My App</span>
          <span class="example-spacer flex-1"></span>
          <button matIconButton class="example-icon favorite-icon" aria-label="Example icon-button with heart icon">
            <mat-icon>favorite</mat-icon>
          </button>
          <button matIconButton class="example-icon" aria-label="Example icon-button with share icon">
            <mat-icon>share</mat-icon>
          </button>
        </mat-toolbar>
`,Hn=`  <mat-toolbar color="primary">
          <mat-toolbar-row>
            <span>Custom Toolbar</span>
          </mat-toolbar-row>

          <mat-toolbar-row>
            <span>Second Line</span>
            <span class="ml-auto"></span>
            <mat-icon class="example-icon" aria-hidden="false"
              aria-label="Example user verified icon">verified_user</mat-icon>
          </mat-toolbar-row>

          <mat-toolbar-row>
            <span>Third Line</span>
            <span class="ml-auto"></span>
            <div class="flex gap-8 items-center">
              <mat-icon class="example-icon" aria-hidden="false" aria-label="Example heart icon">favorite</mat-icon>
              <mat-icon class="example-icon" aria-hidden="false" aria-label="Example delete icon">delete</mat-icon>
            </div>
          </mat-toolbar-row>
        </mat-toolbar>
`,Gn=`  <mat-toolbar>
          <span>MaterialM</span>
        </mat-toolbar>
`;var at=`  import {Component, inject} from '@angular/core';
    import {MatIconModule} from '@angular/material/icon';
    import {MatButtonModule} from '@angular/material/button';
    import {MatToolbarModule} from '@angular/material/toolbar';

    /**
     * @title Basic toolbar
     */
    @Component({
        selector: 'app-toolbar',
        imports: [MatToolbarModule, MatButtonModule, MatIconModule],
        templateUrl: './toolbar.component.html'
    })

    export class AppToolbarComponent {
        constructor() {}
    }
`;var Wn=(()=>{class l{constructor(){this.codeForToolbarBasic=Rn,this.codeForToolbarBasicTs=at,this.codeForToolbarMultiRow=Hn,this.codeForToolbarMultiRowTs=at,this.codeForToolbarOnlyBrand=Gn,this.codeForToolbarOnlyBrandTs=at;}ngOnInit(){}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-toolbar"]],decls:82,vars:9,consts:[[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t","flex!","flex-col","gap-6"],[3,"isTitle"],["Ctitle",""],["output",""],["matIconButton","","aria-label","Example icon-button with menu icon",1,"example-icon"],[1,"example-spacer","flex-1"],["matIconButton","","aria-label","Example icon-button with heart icon",1,"example-icon","favorite-icon"],["matIconButton","","aria-label","Example icon-button with share icon",1,"example-icon"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["color","primary"],[1,"ml-auto"],["aria-hidden","false","aria-label","Example user verified icon",1,"example-icon"],[1,"flex","gap-8","items-center"],["aria-hidden","false","aria-label","Example heart icon",1,"example-icon"],["aria-hidden","false","aria-label","Example delete icon",1,"example-icon"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",0)(1,"div",1)(2,"mat-card-title",2),FN(3,"Toolbar"),nf()(),ya$2(4,"mat-card-content",3)(5,"app-code-view",4)(6,"h4",5),FN(7," Basic "),nf(),ya$2(8,"div",6)(9,"mat-toolbar")(10,"button",7)(11,"mat-icon"),FN(12,"menu"),nf()(),ya$2(13,"span"),FN(14,"My App"),nf(),cD(15,"span",8),ya$2(16,"button",9)(17,"mat-icon"),FN(18,"favorite"),nf()(),ya$2(19,"button",10)(20,"mat-icon"),FN(21,"share"),nf()()()(),ya$2(22,"div",11)(23,"pre"),FN(24,"          "),cD(25,"code",12),FN(26,`
        `),nf()(),ya$2(27,"div",13)(28,"pre"),FN(29,"          "),cD(30,"code",14),FN(31,`
        `),nf()()(),ya$2(32,"app-code-view",4)(33,"h4",5),FN(34," Multi Row "),nf(),ya$2(35,"div",6)(36,"mat-toolbar",15)(37,"mat-toolbar-row")(38,"span"),FN(39,"Custom Toolbar"),nf()(),ya$2(40,"mat-toolbar-row")(41,"span"),FN(42,"Second Line"),nf(),cD(43,"span",16),ya$2(44,"mat-icon",17),FN(45,"verified_user"),nf()(),ya$2(46,"mat-toolbar-row")(47,"span"),FN(48,"Third Line"),nf(),cD(49,"span",16),ya$2(50,"div",18)(51,"mat-icon",19),FN(52,"favorite"),nf(),ya$2(53,"mat-icon",20),FN(54,"delete"),nf()()()()(),ya$2(55,"div",11)(56,"pre"),FN(57,"          "),cD(58,"code",12),FN(59,`
        `),nf()(),ya$2(60,"div",13)(61,"pre"),FN(62,"          "),cD(63,"code",14),FN(64,`
        `),nf()()(),ya$2(65,"app-code-view",4)(66,"h4",5),FN(67," Only Brand "),nf(),ya$2(68,"div",6)(69,"mat-toolbar")(70,"span"),FN(71,"MaterialM"),nf()()(),ya$2(72,"div",11)(73,"pre"),FN(74,"          "),cD(75,"code",12),FN(76,`
        `),nf()(),ya$2(77,"div",13)(78,"pre"),FN(79,"          "),cD(80,"code",14),FN(81,`
        `),nf()()()()()),m&2&&(sS(5),aD("isTitle",true),sS(20),aD("highlight",a.codeForToolbarBasic),sS(5),aD("highlightAuto",a.codeForToolbarBasicTs),sS(2),aD("isTitle",true),sS(26),aD("highlight",a.codeForToolbarMultiRow),sS(5),aD("highlightAuto",a.codeForToolbarMultiRowTs),sS(2),aD("isTitle",true),sS(10),aD("highlight",a.codeForToolbarOnlyBrand),sS(5),aD("highlightAuto",a.codeForToolbarOnlyBrandTs));},dependencies:[er$1,zm,rs,Qf,Ad,ya$1,ka$1,Ib,Eb,Db,Mb,oe,he,le,_],encapsulation:2});}}return l})();var nt=`  import {Component} from '@angular/core';
    import {MatTooltipModule} from '@angular/material/tooltip';
    import {MatButtonModule} from '@angular/material/button';

    /**
     * @title Basic tooltip
     */
    @Component({
        selector: 'app-tooltips',
        imports: [MatButtonModule, MatTooltipModule],
        templateUrl: './tooltips.component.html'
    })

    export class AppTooltipsComponent {
        constructor() {}
    }
`,Vn=`  import {Component} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {MatCheckboxModule} from '@angular/material/checkbox';
    import {MatTooltipModule} from '@angular/material/tooltip';
    import {MatButtonModule} from '@angular/material/button';

    /**
     * @title Tooltip that can be disabled
     */
    @Component({
        selector: 'app-tooltips',
        imports: [MatButtonModule, MatTooltipModule, MatCheckboxModule, FormsModule, ReactiveFormsModule],
        templateUrl: './tooltips.component.html'
    })

    export class AppTooltipsComponent {
        constructor() {}

        disabled = new FormControl(false);
    }
`,Un=`  import {Component} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {MatTooltipModule} from '@angular/material/tooltip';
    import {MatButtonModule} from '@angular/material/button';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Tooltip with a show and hide delay
     */
    @Component({
        selector: 'app-tooltips',
        imports: [
            MatFormFieldModule,
            MatInputModule,
            FormsModule,
            ReactiveFormsModule,
            MatButtonModule,
            MatTooltipModule,
        ],
        templateUrl: './tooltips.component.html'
    })

    export class AppTooltipsComponent {
        constructor() {}

        showDelay = new FormControl(1000);
        hideDelay = new FormControl(2000);
    }
`,zn=`  import {Component} from '@angular/core';
    import {FormControl, FormsModule, ReactiveFormsModule} from '@angular/forms';
    import {MatTooltipModule} from '@angular/material/tooltip';
    import {MatButtonModule} from '@angular/material/button';
    import {MatInputModule} from '@angular/material/input';
    import {MatFormFieldModule} from '@angular/material/form-field';

    /**
     * @title Tooltip with a changing message
     */
    @Component({
        selector: 'app-tooltips',
        imports: [
            MatFormFieldModule,
            MatInputModule,
            FormsModule,
            ReactiveFormsModule,
            MatButtonModule,
            MatTooltipModule,
        ],
        templateUrl: './tooltips.component.html'
    })

    export class AppTooltipsComponent {
        constructor() {}

        message = new FormControl('Info about the action');
    }
`;var jn=`  <button mat-flat-button color="primary" matTooltip="Info about the action">
              Button
            </button>
`,Kn=`  <button mat-flat-button color="primary" matTooltip="Info about the action">
              Button
            </button>
`,Xn=`  <button mat-flat-button color="primary" matTooltip="Info about the action"
              [matTooltipDisabled]="disabled.value" class="me-2">
              Action
            </button>

            <mat-checkbox [formControl]="disabled" class="example-disabled-checkbox">
              Tooltip disabled
            </mat-checkbox>
`,Qn=`  <button mat-flat-button color="primary" #tooltip="matTooltip" matTooltip="Info about the action"
              matTooltipPosition="below" matTooltipHideDelay="100000">
              Below
            </button>
            <button mat-flat-button color="accent" #tooltip="matTooltip" matTooltip="Info about the action"
              matTooltipPosition="above" class="ms-2" matTooltipHideDelay="100000">
              Above
            </button>
            <button mat-flat-button color="warn" #tooltip="matTooltip" matTooltip="Info about the action"
              matTooltipPosition="left" class="ms-2" matTooltipHideDelay="100000">
              Left
            </button>
            <button mat-flat-button color="primary" #tooltip="matTooltip" matTooltip="Info about the action"
              matTooltipPosition="right" class="ms-2" matTooltipHideDelay="100000">
              Right
            </button>
`,qn=`  <div class="grid grid-cols-12 gap-6">
              <div class="col-span-12 sm:col-span-4">
                <mat-form-field class="w-full" appearance="outline">
                  <mat-label>Show delay</mat-label>
                  <input matInput type="number" [formControl]="showDelay" />
                  <mat-hint>milliseconds</mat-hint>
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-4">
                <mat-form-field class="w-full" appearance="outline">
                  <mat-label>Hide delay</mat-label>
                  <input matInput type="number" [formControl]="hideDelay2" />
                  <mat-hint>milliseconds</mat-hint>
                </mat-form-field>
              </div>
              <div class="col-span-12 sm:col-span-4">
                <button mat-flat-button color="primary" matTooltip="Info about the action"
                  [matTooltipShowDelay]="showDelay.value" [matTooltipHideDelay]="hideDelay2.value">
                  Action
                </button>
              </div>
            </div>
`,Yn=`  <mat-form-field class="w-full" appearance="outline">
              <mat-label>Tooltip message</mat-label>
              <input matInput [formControl]="message" />
            </mat-form-field>

            <button mat-flat-button color="primary" [matTooltip]="message.value || ''"
              aria-label="Button that displays a tooltip with a custom message">
              Action
            </button>
`;var Jn=(()=>{class l{constructor(){this.codeForTooltipsBasic=jn,this.codeForTooltipsBasicTs=nt,this.codeForTooltipsUppercase=Kn,this.codeForTooltipsUppercaseTs=nt,this.codeForTooltipsDisabledClick=Xn,this.codeForTooltipsDisabledClickTs=Vn,this.codeForTooltipsPosition=Qn,this.codeForTooltipsPositionTs=nt,this.codeForTooltipsShowAndHide=qn,this.codeForTooltipsShowAndHideTs=Un,this.codeForTooltipsChangeMessage=Yn,this.codeForTooltipsChangeMessageTs=zn,this.disabled=new ht(false),this.showDelay=new ht(1e3),this.hideDelay2=new ht(2e3),this.message=new ht("Info about the action");}static{this.\u0275fac=function(m){return new(m||l)};}static{this.\u0275cmp=$_({type:l,selectors:[["app-tooltips"]],decls:140,vars:26,consts:[["tooltip","matTooltip"],[1,"cardWithShadow","theme-card","mb-0!"],[1,"p-6"],[1,"mb-0"],[1,"border-border","border-t"],[1,"grid","grid-cols-12","gap-6"],[1,"col-span-12","lg:col-span-6"],[3,"isTitle"],["Ctitle",""],["output",""],["mat-flat-button","","color","primary","matTooltip","Info about the action"],["htmlView",""],["language","html","lineNumbers","",3,"highlight"],["tsView",""],["language","ts","lineNumbers","",3,"highlightAuto"],["mat-flat-button","","color","primary","matTooltip","Info about the action","matTooltipClass","uppercase"],["mat-flat-button","","color","primary","matTooltip","Info about the action",1,"me-2",3,"matTooltipDisabled"],[1,"example-disabled-checkbox",3,"formControl"],["mat-flat-button","","color","primary","matTooltip","Info about the action","matTooltipPosition","below","matTooltipHideDelay","100000"],["mat-flat-button","","color","accent","matTooltip","Info about the action","matTooltipPosition","above","matTooltipHideDelay","100000",1,"ms-2"],["mat-flat-button","","color","warn","matTooltip","Info about the action","matTooltipPosition","left","matTooltipHideDelay","100000",1,"ms-2"],["mat-flat-button","","color","primary","matTooltip","Info about the action","matTooltipPosition","right","matTooltipHideDelay","100000",1,"ms-2"],[1,"col-span-12","sm:col-span-4"],["appearance","outline",1,"w-full"],["matInput","","type","number",3,"formControl"],["mat-flat-button","","color","primary","matTooltip","Info about the action",3,"matTooltipShowDelay","matTooltipHideDelay"],["matInput","",3,"formControl"],["mat-flat-button","","color","primary","aria-label","Button that displays a tooltip with a custom message",3,"matTooltip"]],template:function(m,a){m&1&&(ya$2(0,"mat-card",1)(1,"div",2)(2,"mat-card-title",3),FN(3,"Tooltips"),nf()(),ya$2(4,"mat-card-content",4)(5,"div",5)(6,"div",6)(7,"app-code-view",7)(8,"h4",8),FN(9," Basic "),nf(),ya$2(10,"div",9)(11,"button",10),FN(12," Button "),nf()(),ya$2(13,"div",11)(14,"pre"),FN(15,"              "),cD(16,"code",12),FN(17,`
            `),nf()(),ya$2(18,"div",13)(19,"pre"),FN(20,"              "),cD(21,"code",14),FN(22,`
            `),nf()()()(),ya$2(23,"div",6)(24,"app-code-view",7)(25,"h4",8),FN(26," Uppercase "),nf(),ya$2(27,"div",9)(28,"button",15),FN(29," Button "),nf()(),ya$2(30,"div",11)(31,"pre"),FN(32,"              "),cD(33,"code",12),FN(34,`
            `),nf()(),ya$2(35,"div",13)(36,"pre"),FN(37,"              "),cD(38,"code",14),FN(39,`
            `),nf()()()(),ya$2(40,"div",6)(41,"app-code-view",7)(42,"h4",8),FN(43," Disabled on click "),nf(),ya$2(44,"div",9)(45,"button",16),FN(46," Action "),nf(),ya$2(47,"mat-checkbox",17),FN(48," Tooltip disabled "),nf(),t_(),nf(),ya$2(49,"div",11)(50,"pre"),FN(51,"              "),cD(52,"code",12),FN(53,`
            `),nf()(),ya$2(54,"div",13)(55,"pre"),FN(56,"              "),cD(57,"code",14),FN(58,`
            `),nf()()()(),ya$2(59,"div",6)(60,"app-code-view",7)(61,"h4",8),FN(62," Position "),nf(),ya$2(63,"div",9)(64,"button",18,0),FN(66," Below "),nf(),ya$2(67,"button",19,0),FN(69," Above "),nf(),ya$2(70,"button",20,0),FN(72," Left "),nf(),ya$2(73,"button",21,0),FN(75," Right "),nf()(),ya$2(76,"div",11)(77,"pre"),FN(78,"              "),cD(79,"code",12),FN(80,`
            `),nf()(),ya$2(81,"div",13)(82,"pre"),FN(83,"              "),cD(84,"code",14),FN(85,`
            `),nf()()()(),ya$2(86,"div",6)(87,"app-code-view",7)(88,"h4",8),FN(89," Show and Hide "),nf(),ya$2(90,"div",9)(91,"div",5)(92,"div",22)(93,"mat-form-field",23)(94,"mat-label"),FN(95,"Show delay"),nf(),cD(96,"input",24),t_(),ya$2(97,"mat-hint"),FN(98,"milliseconds"),nf()()(),ya$2(99,"div",22)(100,"mat-form-field",23)(101,"mat-label"),FN(102,"Hide delay"),nf(),cD(103,"input",24),t_(),ya$2(104,"mat-hint"),FN(105,"milliseconds"),nf()()(),ya$2(106,"div",22)(107,"button",25),FN(108," Action "),nf()()()(),ya$2(109,"div",11)(110,"pre"),FN(111,"              "),cD(112,"code",12),FN(113,`
            `),nf()(),ya$2(114,"div",13)(115,"pre"),FN(116,"              "),cD(117,"code",14),FN(118,`
            `),nf()()()(),ya$2(119,"div",6)(120,"app-code-view",7)(121,"h4",8),FN(122," Change Message "),nf(),ya$2(123,"div",9)(124,"mat-form-field",23)(125,"mat-label"),FN(126,"Tooltip message"),nf(),cD(127,"input",26),t_(),nf(),ya$2(128,"button",27),FN(129," Action "),nf()(),ya$2(130,"div",11)(131,"pre"),FN(132,"              "),cD(133,"code",12),FN(134,`
            `),nf()(),ya$2(135,"div",13)(136,"pre"),FN(137,"              "),cD(138,"code",14),FN(139,`
            `),nf()()()()()()()),m&2&&(sS(7),aD("isTitle",true),sS(9),aD("highlight",a.codeForTooltipsBasic),sS(5),aD("highlightAuto",a.codeForTooltipsBasicTs),sS(3),aD("isTitle",true),sS(9),aD("highlight",a.codeForTooltipsUppercase),sS(5),aD("highlightAuto",a.codeForTooltipsUppercaseTs),sS(3),aD("isTitle",true),sS(4),aD("matTooltipDisabled",a.disabled.value),sS(2),aD("formControl",a.disabled),r_(),sS(5),aD("highlight",a.codeForTooltipsDisabledClick),sS(5),aD("highlightAuto",a.codeForTooltipsDisabledClickTs),sS(3),aD("isTitle",true),sS(19),aD("highlight",a.codeForTooltipsPosition),sS(5),aD("highlightAuto",a.codeForTooltipsPositionTs),sS(3),aD("isTitle",true),sS(9),aD("formControl",a.showDelay),r_(),sS(7),aD("formControl",a.hideDelay2),r_(),sS(4),aD("matTooltipShowDelay",a.showDelay.value)("matTooltipHideDelay",a.hideDelay2.value),sS(5),aD("highlight",a.codeForTooltipsShowAndHide),sS(5),aD("highlightAuto",a.codeForTooltipsShowAndHideTs),sS(3),aD("isTitle",true),sS(7),aD("formControl",a.message),r_(),sS(),aD("matTooltip",a.message.value||""),sS(5),aD("highlight",a.codeForTooltipsChangeMessage),sS(5),aD("highlightAuto",a.codeForTooltipsChangeMessageTs));},dependencies:[$t,Oa$1,tr$1,nr$2,pb,Vh,jo$1,Il,Dh,Ph,Tl,Qf,Kf,ii,Ye,Ib,Eb,Db,Mb,eg,Jp,Gn$1,nn$1,oe,he,le,_],encapsulation:2});}}return l})();var Id=[{path:"",children:[{path:"badge",component:ki,data:{title:"Badge",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Badge"}]}},{path:"expansion",component:ba,data:{title:"Expansion Panel",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Expansion Panel"}]}},{path:"chips",component:Qi,data:{title:"Chip",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Chip"}]}},{path:"dialog",component:oa,data:{title:"Dialog",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Dialog"}]}},{path:"lists",component:Ea,data:{title:"Lists",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Lists"}]}},{path:"divider",component:sa,data:{title:"Divider",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Divider"}]}},{path:"menu",component:wa,data:{title:"Menu",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Menu"}]}},{path:"paginator",component:Na,data:{title:"Paginator",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Paginator"}]}},{path:"progress",component:Ka,data:{title:"Progress",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Progress"}]}},{path:"progress-spinner",component:Ha,data:{title:"Progress Spinner",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Progress Spinner"}]}},{path:"ripples",component:qa,data:{title:"Ripples",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Ripples"}]}},{path:"slide-toggle",component:an,data:{title:"Slide Toggle",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Slide Toggle"}]}},{path:"slider",component:pn,data:{title:"Slider",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Slider"}]}},{path:"snackbar",component:Sn,data:{title:"Snackbar",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Snackbar"}]}},{path:"tabs",component:On,data:{title:"Tabs",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Tabs"}]}},{path:"toolbar",component:Wn,data:{title:"Toolbar",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Toolbar"}]}},{path:"tooltips",component:Jn,data:{title:"Tooltips",urls:[{title:"Dashboard",url:"/dashboards/dashboard1"},{title:"Tooltips"}]}}]}];export{Id as UiComponentsRoutes};