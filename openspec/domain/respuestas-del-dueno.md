# Owner answers — the agency's own words

Domain facts confirmed directly by **Nicolás Demaría**, owner of Del Lago Servicios Inmobiliarios
(Sunchales, Santa Fe; corredor inmobiliario, matrícula CCI Santa Fe N°420).

## What this file is for, and what it is not

A specification says **what the system does**. This file says **where that came from**: who said it,
when, and what we believed before they said it.

The two are deliberately kept apart. A spec that carried its own provenance would be unreadable, and
provenance that lived only inside specs would be lost for every fact whose change has not been
written yet — which is most of what follows. When a rule below reaches a specification, the spec
states the rule and cites this file. Neither repeats the other.

**Rules for maintaining it.** Add a round, never rewrite one. If a later answer contradicts an
earlier one, leave both and say so — the contradiction is information. Keep the owner's own Spanish
where the exact wording carries meaning; a translation of a domain term is a interpretation, and
interpretations are what this file exists to protect against.

Quotations are what the owner said. Everything under **What this means** is our reading of it, and
may be wrong.

---

## Open — not answered yet

These block nothing today. Each names the change that needs it.

| # | Question | Needed by |
|---|----------|-----------|
| 1 | **The exact current receipt number.** Numbering continues from it; see §7. | **Blocks `cobranza`** — the first receipt the system issues cannot be numbered without it |
| 2 | Where the administration rate belongs — on the contract or on the owner relationship. See §3. | `cobranza`, and possibly a revision of `lease-contract` |
| 3 | Whether the two-part receipt (§1) means one sheet per party, or one sheet total. | `cobranza` |

---

## Round 3 — 2026-12-28, meeting

Sources: what Nicolás said, relayed by Tomás; screenshots of his spreadsheet and of his current system; and one real monthly email,
kept out of this repository because it holds personal data and bank account numbers. Quotations marked *(relayed)* are Tomás's words,
not the owner's. Tomás and his partner went over it again on 2026-12-31; what they were not sure of says so.

### 18. VAT on the receipt

> *"En el recibo que también tenga el IVA."* *(relayed)*

The monthly email of one contract itemises it: VAT is **21% of the rent alone**, and it is **added** to what the tenant pays. The
administration fee on that same contract is 8% of the rent **without** VAT.

**What this means.** VAT looks like a property of the contract, not of every receipt: the lessor there may be a company (§24), and the rents
visible in the spreadsheet show no VAT. Which contracts carry it is a question for his accountant, not for us. §8 still stands: the
receipt is not an invoice.

### 19. Receipts are emailed when the collection is confirmed

> *"Una vez que genera el recibo que se mande directamente al mail de los inquilinos y propietarios."* *(relayed)*

Each party gets their own receipt. **A checkbox decides whether it is emailed**, and printing stays available either way. When a party
has no email, the agency sends it by hand. Annulling a collection sends **no** email for now.

**What this means.** A failed email must never undo a collection that was already confirmed.

### 20. Two notices: start of month and overdue

He wants **both**. Both are sent by pressing a button, not automatically.

- **Start of month:** to every tenant with an email on file. Today it is sent when the tenant asks for it. The exact day was not said.
- **Overdue:** on **day 11**. Not to the codeudor; that may be offered later as an improvement.

The start-of-month rows, in order: *alquiler, impuesto IVA, interés 2% diario, tasa comunal, impuesto inmobiliario, honorarios, sellado,
total*. Rows that do not apply are printed with zero. Then it says how much to transfer to each party (§21).

**Sending limit.** Google publishes 500 emails a **day**, not a month, and blocks sending for 1 to 24 hours beyond it
(<https://support.google.com/mail/answer/22839>). The mailbox will be a Gmail account the agency already has.

### 21. The tenant always makes two transfers

At the start of the month the agency emails each tenant what to pay to whom, and the tenant makes **two transfers**: the total minus the
administration fee to the lessor, and the fee to the agency. The receipt is sent once both proofs of payment arrive. *"Siempre es
así"* *(relayed)*.

**What we believed before.** That the agency collected the whole amount and then paid the owner, which is why a settlement to owners
(`liquidacion-al-dueno`) was planned.

**What this means.** The agency does not hold the lessor's money, so that settlement may not be needed at all. The start-of-month notice
needs each lessor's bank account, which the system does not store. Not asked: what happens with a tenant who pays in cash, and which
account is used when a contract has several lessors.

### 22. Stamp tax (*Impuesto de Sellos*) receipt

He wants the screen **exactly like the one in his current system**, because he is used to it. Screen: *locatario, propietario, fecha,
monto contrato, alícuota 10%, alícuota 1%, alícuota* (typed) *, total*. Paper: original and duplicate on one sheet, its own numbering
(N° 500 on the 18/06/2026 sample), signed by the tenant and the agency. It seemed to be separate from the cash desk; neither Tomás nor
his partner was sure.

**What the law says** (researched 2026-12-31). The rates are **per mil**, although the screen says "%". The provincial tax office's 2023
text gives 1 per mil for a sole permanent home and 5 per mil for other uses, plus 5 per mil when there is a guarantee
(<https://www.santafe.gob.ar/index.php/web/content/download/135403/669702/file/LIA%20Impuesto%20de%20Sellos%20(Art.%2015%20a%2026)%202023.pdf>).
Press coverage of API Resolution 33/2024 gives the base as the first month's rent times the months of the contract, and 7.5 per mil for
the guarantee at that time, so **rates change** and must stay editable.

**What this means.** The sample fits: 12,000,000 at "5,00" gives 60,000, and its "1000,00" is the divisor, not an amount. "10%" is
probably 5 + 5, other uses with a guarantee; that is our inference. How the 10% and 1% boxes are filled is **not known**: a sample that
uses them is needed before copying the screen.

### 23. He adds his own indices

He wants to add **whichever index he likes**. He uses the same index months the system does, and he hardly uses RIPTE.

### 24. At least one lessor may be a company

Not said; inferred from the email of §18, where the lessor's share is transferred to an S.A. The lessor could still be a person
using a company's account. To confirm with him. A party today requires a first and a last name.

### 25. The spreadsheet

He will hand over a copy; it holds confidential data. Visible columns: tenant, property, neighbourhood, price, fee percentage, fee,
contract expiry, next adjustment, index, "aumento" (6 on every visible row, presumably months), and one cell per month reading "pago" or "//////". Fee rates
are per contract (8% mostly, 6% on one).

Not visible there: DNI, phone, email, lessor, guarantors, contract start date, amount owed. Tenants and owners are recorded in his current
system, so loading needs both sources. Where the debts are is not known. "//////" was not asked; Tomás's guess is a month without a contract.

### 26. Short answers

- One debt per contract, which settles the open split in §9.
- From 1 to 10 guarantors per contract.
- Partial payments: still not accepted (§6).
- He says he has never missed an adjustment.
- Storing scanned signed contracts: yes.
- ARCA invoices: he keeps doing them himself; not ours (§10).
- *Depósito en garantía* and *Reserva*: he uses **both**. How each is charged, held and returned was not asked. Since DNU 70/2023 the
  deposit's amount and return are whatever the contract says, so the system must not assume a rule.
- Statistics: he wants them; the team chooses which.
- Installation and training happen when the work is finished, on a Saturday, with him and his employees. No trial was installed.
- **The price was not discussed.**

---

## Round 2 — 2026-09-23, meeting

### 1. The receipt is one sheet with two parts

> *"Uno se lo lleva, otro se lo quedan ellos. La parte de la derecha es la que comparten, la otra es
> la que se quedan con la firma del propietario."*

**What we believed before.** From the two real receipts (N° 24269 and N° 24270) the project inferred
**two independent documents** of a single collection event, drawn from one correlative sequence and
differing only by the sign of the honorarios line. That reading is recorded at
`openspec/changes/archive/2026-09-14-contract-and-parties/exploration.md:8` and `:101`.

**What this means.** The earlier reading is at least incomplete. Before `cobranza` is specified, the
two physical receipts must be re-examined with this description in hand. Do not carry the
two-independent-documents model forward without re-deriving it.

> The conclusion that a contract may have **1..N lessors** does not depend on this. It is
> independently supported by the lease itself ("LAS LOCADORAS"), so it stands regardless.

### 2. Honorarios contractuales — a second, unmodelled concept

> *"Lo llaman honorarios contractuales. Las paga el inquilino."*
> *"Aparece junto con lo que paga de alquiler."*
> *"Son cuotas fijas."* — *"hasta 6 en total"*, later stated more precisely as **1 to 6**: paying
> the whole amount at once is simply one instalment.
> *"No se va antes de pagar todas las cuotas, se cerrará contrato luego de pagar todo lo que adeuda."*

**The two honorarios, side by side.** This is the distinction to get right, because the two are
charged to different people, computed differently, and printed on different parts of the receipt.

| | **Honorarios de administración** | **Honorarios contractuales** |
|---|---|---|
| Who pays | The **owner** | The **tenant** |
| What it is | A **PERCENTAGE** of the rent — 8%, 6%, it varies by owner | A fixed **AMOUNT** for handling the contract |
| What it pays for | Managing the property, month to month | Setting up the contract, once |
| When | **Every month**, for the life of the contract | **Once**, at signing |
| How it is paid | Deducted from the owner's monthly liquidation | In **1 to 6 fixed instalments** |
| Where it prints | The **owner's** part of the receipt | The **tenant's** part of the receipt |
| Does it adjust? | Yes, implicitly — it is a percentage of a rent that adjusts | **No.** The instalments are fixed at signing |

**What this means for the model.**

- Never store the tenant's honorarios as a percentage. It is an amount, agreed once.
- "1 to 6" means paying in full is simply **one instalment**, not a separate case. Do not model a
  single payment and an instalment plan as two different things.
- The instalments are **FIXED**: they do not move when the rent adjusts. Store an amount and a
  count; compute nothing. This is the opposite of the owner's rate, which rides the rent up.
- The tenant's instalment appears on the **monthly receipt beside the rent**, but only on the
  **tenant's** part. The owner's part never carries it.
- A contract **cannot close while the tenant still owes**, so the case "tenant leaves with
  instalments outstanding" does not exist.

**Consequences.**

1. **This breaks an assumption.** The project believed the two documents of one collection differ
   only by the sign of the honorarios. They do not: the tenant's part carries a line the owner's
   part does not.
2. **"Honorarios" now names two different things.** Every use of the word written before
   2026-09-23 means *honorarios de administración* — the monthly percentage paid by the **owner**.
   Anything written from now on must say which one it means. A note to this effect is in
   `openspec/specs/lease-contract/spec.md`.
3. **Nothing models any of this.** A repository-wide search for `honorarios` returns only the
   owner's monthly percentage.
4. **`Contract.End()` has no solvency check.** `src/Inmobiliaria.Domain/Leasing/Contract.cs:254`
   lets a contract reach `Ended` regardless of what is owed. That is not a defect — the rule did not
   exist when it was written — but it is now a requirement for `cobranza`.

### 3. The administration rate — still open

Confirmed in round 1: the rate **varies by owner, not by unit**. The implementation stores it on
`Contract` (`src/Inmobiliaria.Domain/Leasing/Contract.cs:24`), a placement chosen deliberately at
`openspec/changes/archive/2026-09-14-contract-and-parties/proposal.md:63`, on the grounds that the
administration mandate is cláusula DÉCIMA SEXTA **of the lease itself** rather than a separate
agreement with the owner.

The cost of that placement: an owner holding several contracts carries the same rate copied into
each, with nothing binding the copies together.

**Status: OPEN.** The team is reviewing it. Recorded here so the question is not lost and so nobody
treats the current placement as settled.

### 4. "Otros Conceptos" is a signed amount

> *"Solo seguros quiere que aparezca diferente, otra opción más, afuera de otros conceptos. Lo demás
> que aparezca como otros conceptos que él pondría."*
> *"También tiene que sumar o restar."*

On the Abregu receipt, the two lines that prompted this:

| Line | What it is |
|---|---|
| **$23.382** — "Otros Conceptos" | Whatever he needs it to be. He works the figure out elsewhere and types the result, writing it negative when it subtracts. *"No importa saber exactamente qué es."* |
| **$28.900** — tasa municipal | What the municipality charges. Typed by hand; there is no API for it and never will be. |

**What this means.**

- The amount on that line **carries a sign**. Modelling it as a positive amount would be wrong from
  the first day.
- **Seguros gets its own line**, separate from the free field.
- Neither figure is computed by the system. Both are entered.

> **Warning for whoever writes the collection lines.** This repository guards several amounts as
> strictly positive — `monthlyRent` at `Contract.cs:67` and `:98`, and index levels in
> `IndexValue.cs`. Those guards are correct where they are. Copying one onto a receipt line by
> reflex would be a defect.

### 5. The adjustment index is chosen per contract

> *"Generalmente está utilizando casi siempre ICL."* — and he wants to choose per contract,
> according to what is agreed with all parties.
> On the Abregu contract's IPC/RIPTE average: *"No, hace el promedio aparte"* — by hand.

Calculator he uses: <https://ikiwi.net.ar/calculadoras/ajuste-alquiler-ipc/>

Its inputs are contract start month, duration in years, adjustment frequency (monthly through
annual) and initial rent; it returns the whole adjustment schedule by IPC. It does **not** average
IPC with RIPTE — no published calculator does, because that average is a term of the contract, not
an index. The same site publishes ICL and Casa Propia calculators.

**What this means: nothing to change.** This is already modelled correctly.

- `openspec/specs/rent-adjustment/spec.md:13` requires 1..N index references with the rule derived
  from the count.
- `src/Inmobiliaria.Domain/Leasing/AdjustmentClause.cs:27` derives it rather than storing it:
  `_indices.Count == 1 ? CombinationRule.Single : CombinationRule.Average`.
- ICL is already a first-class catalog index at `openspec/specs/economic-index/spec.md:7`.

A contract adjusting by ICL alone works today; so does one averaging IPC and RIPTE. The system
computing the average is the intended improvement over doing it by hand — not a conflict.

### 6. Only total payments

> *"No puede pagar todo junto. No se permiten pagos parciales, si totales."*

**What this means.** No partial-payment state, no part-paid month, no balance within a period. This
closes an open question raised at
`openspec/changes/archive/2026-09-14-contract-and-parties/exploration.md:249`.

### 7. Receipt numbering continues

> *"Desde donde quedaron. Ellos. No desde 0."*

**What this means.** The sequence carries on from the agency's current number. The receipts analysed
(24269 / 24270) are dated 19/08/2026 on their face; the agency keeps numbering after them, so the number at go-live is a different one and **is not yet known** —
see the open list above. Nothing in the repository addresses numbering at all today.

### 8. Tax regime — "mostly"

> *"Es del consumidor final mayormente."*
> *"En caso de que tenga que facturar otra cosa iría en una factura aparte."*

**What this means.** The word *mayormente* is the load-bearing one: it is **not** a constant.
Anything needing different tax treatment leaves the receipt entirely and becomes a separate invoice.

This confirms the mitigation already chosen: the tax regime belongs to the **document**, not to the
collection, so the tenant's and the owner's parts can differ without a schema change.

### 9. Opening balances — typed by hand, from an Excel they already keep

> 2026-09-23: *"Cada inquilino deberá lo que falta que pague, arrancan todos con saldos antes,
> nosotros a mano cargaremos todos los datos de cada persona."*
>
> 2026-10-06, asked whether they track a running account today at all: *"Lo llevan en un excel con la
> deuda de cada inquilino, cuando carguemos los datos, vamos a cargar lo que esa persona le debe y lo
> que no, lo mas actualizado."*

**What this means.** `cuenta corriente` needs a way to type an opening balance, loaded by the agency.
No automated migration and no import from the old system.

**The figure already exists.** This was the open question, and the answer is the good one: the
agency keeps a spreadsheet of what each tenant owes, so loading is transcription rather than
reconstruction. Nobody has to work out, tenant by tenant, which months are unpaid. That is the
difference between an afternoon and a project, and it matters to any go-live date.

**Two corrections to earlier wording, both from the 2026-10-06 answer:**

1. **"Nobody starts at zero" was too strong.** They will load *"lo que esa persona le debe y lo que
   no"* — some tenants are up to date and start at zero. The design is unaffected, since an opening
   balance is typed either way, but the specification must not claim every account opens with a debt.
2. **Their spreadsheet is per TENANT; this capability's account is per CONTRACT.** For a tenant with
   one contract these coincide. For a tenant holding two, somebody has to decide how the figure
   splits at load time. This is a data-entry question to settle when loading begins, not a modelling
   problem — but it must not be discovered on the day.

This is good news for scope — but note that
`openspec/changes/users-and-roles/proposal.md:319` currently reasons from "no real agency data yet",
which is true today and stops being true the day they start loading.

### 10. Electronic invoicing is OUT OF SCOPE

> *"Sí, las hace él."* — through the **ARCA web portal, by hand.** No digital certificate, no
> invoicing software.

He would like the system to do it *("si el sistema las podría hacer le ahorra un paso")* and was
told explicitly, in the meeting, that it is a **separate, later project** — not part of this one.

**What this means.** Integrating would start from zero: digital certificate tied to his CUIT, WSAA
authentication, WSFE, punto de venta registration, homologación before production. And the liability
is his, not ours: a wrongly issued invoice is a fiscal problem for the agency.

**Recorded here because nothing in the repository says it.** A search for `ARCA`, `AFIP` and
`factura` returns nothing, while `cobranza` is repeatedly scoped as "collection, receipts and PDF
output" — close enough that a future reader could route invoicing into it. They should not.

### 11. Rounding

> *"De última lo redondean ellos"* — at the register. A decimal result does not bother them.
> Asked, as an optional nicety: that the system offer a rounding option.

**What this means.** The truncation rule stands and is no longer an inference. Two things that sound
contradictory are both true and describe different moments: the **printed document truncates**, and
the agency then rounds the **physical cash** when it changes hands.

The requested rounding option is additive. `src/Inmobiliaria.Domain/Leasing/RoundingRule.cs` already
anticipates a second member.

### 16. Receipt-only amounts, and which month a payment settles

Asked 2026-09-26, before writing the cuenta corriente proposal.

> On "Otros Conceptos", tasa municipal and seguros: *"los escribiría en el recibo a la hora de
> cerrarlo."*
> On a tenant three months behind who pays one month: *"Estaría pagando el primero que adeuda."*

**What this means.**

- Those three amounts **do not accrue as debts.** They come into existence when a receipt is
  closed, not before. They belong to the collection change, not to cuenta corriente.
- It is also the only shape that could work: the system has no source for the municipal tax. The
  owner reads it elsewhere and writes it down.
- **Therefore the running balance covers rent, honorarios contractuales instalments and recargo —
  and nothing else.** Municipal tax, insurance and "Otros Conceptos" appear for the first time on
  the receipt. The screen must say what the figure covers, or someone will read it as the whole of
  what is about to be charged.
- **A payment settles the OLDEST unpaid period.** The operator does not choose. That removes a
  decision from the screen and with it a whole class of misapplied-payment error. It also means the
  tenant pays their most expensive month first, since the oldest period carries the most days of
  recargo — correct, and worth stating so nobody later "fixes" it.

### 17. Rescission with a debt, and what happens to the recargo

Asked 2026-10-06, while writing the cuenta corriente proposal. An earlier draft of that proposal had
assumed a contract could not be rescinded while money was owed; this answer corrects it.

> *"Se puede rescindir un contrato y que luego aparezca un plan de pagos el cual indique como se va a
> ir pagando... lo conveniente seria que se pueda rescindir el contrato por mas que se deba dinero."*
>
> On the recargo: *"Con el plan de pago activo se pausa ese 2%, ademas de que el contrato ya se
> terminó, ahora ambos firmaron ese plan de pago, se llama novacion o transformacion de la
> obligacion, cuando ambas partes rescinden el contrato ese 2% se pausa en el dia que firmaron y se
> aplica ese plan de pago."*

**What this means.**

- **A contract CAN be rescinded while money is still owed.** The tenant moves out, the debt remains,
  and a payment plan is arranged. The system must be able to represent this; a rule blocking it would
  make the system state something false — a contract reading Active for somebody who has moved out.
- **Signing the plan is a *novación***, a transformation of the obligation. This is a legal concept,
  not a figure of speech, and the difference is load-bearing: the original obligation is
  **extinguished and replaced**, not suspended.
- **The recargo stops on the signing date.** What accrued up to that day is final and becomes part of
  what the plan covers. Nothing accrues afterwards, because the debt it was accruing against no
  longer exists.
- **Model it as a dated event, never as a flag.** "Paused" invites the question "since when?" with no
  answer in the data. The signing date IS the legal effect, so the frozen figure is written into the
  ledger as a dated movement and any earlier date still reads correctly.


**Follow-up asked and answered the same day: what if the tenant defaults on the plan?**

> *"Si el inquilino vuelve a fallar se le aplicaria el 2% diario vuelve a correr inmediatamente sobre
> el saldo que quedó colgado, contando desde el día exacto en que fallaste la cuota. Igualmente va a
> depender de que es lo que firman ellos, porque seguramente nicolas conoce a la persona y si sabe
> que no puede pagarla en tiempo y forma esa decision tan agresiva no les viene bien a ninguna de las
> partes. No se si se podria hacer que nicolas decida eso cuando estan por firmar ese plan de pagos?"*

**Clarified the same day, with the owner's own worked example:**

> *"Desde el dia que volvió a incumplir la mora, sobre el precio que tiene. Pagó 2 cuotas de 100000 y
> todavia le faltan 300000, se le aplicarian a esos 300."*

**What this means.** The 2% restarts on the day the instalment was missed, and its base is **the
balance still outstanding on the plan** — not the missed instalment, and not the original debt.

| Plan total | Paid | Outstanding | Recargo base |
|---|---|---|---|
| $500,000 | $200,000 (two instalments of $100,000) | $300,000 | **$300,000** |

Two consequences worth stating before anyone designs this. The base is **not fixed**: if the tenant
resumes paying, the outstanding balance falls and the daily figure falls with it, so this is a
surcharge on a moving amount rather than a fixed daily sum. And the original debt that preceded the
plan is irrelevant from the signing date onward, which is the *novación* doing exactly what it is
supposed to do. **But the terms are whatever the two parties
signed**, and the agency owner sets them when the plan is drawn up, because he knows the person: an
aggressive rate on somebody who has already proven they cannot pay recovers nothing.

**Consequence for the model, and it reaches back into cuenta corriente:** the recargo calculation
must take its rate and grace period **from the obligation it is measuring**, never from a constant.
A lease supplies 2% per day from its own due day; a payment plan supplies its own figures. This is
the same pattern the project already follows for the adjustment clause, the honorarios percentage and
the rent split — what the paper says, the record carries. Built this way from the start, the
payment-plan change never has to touch the recargo calculation.


---

## Round 1 — 2026-09-05, written questions

### 12. Recargo has no cap

2% per day, simple, from the day of mora, with **no upper limit**. At roughly three months of
non-payment he refers the matter to lawyers (cláusula QUINTA: two unpaid months allow termination).

**What this means.** The cap is legal, not arithmetic. The system MUST NOT cap the calculation.

### 13. One receipt per period

If a tenant pays two months at once, **two separate receipts** are issued, each reporting its own
month. There is no consolidated multi-period receipt.

### 14. The administration rate varies by owner, not by unit

The 8% on the analysed receipts is the rate for VICO LESLIE / VICO ALEJANDRA specifically, not a
system constant. An early draft specification said "porcentaje_comision configurable por unidad" —
that was wrong. See §3 above for where it is stored and why that is still open.

### 15. The Empleado role is the development team's call

The owner deferred it. Settled by the team and the project owner during `users-and-roles`: the
Empleado does everything operational and is excluded from exactly two things — user management and
aggregate business reporting.
