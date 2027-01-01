// Post-analysis pass: keep a function starting at every "function:" entry in the symbols file.
// ApplySymbols creates these functions before analysis, but analysis can fold one into a
// neighbour afterwards (Ghidra 12.2 did this to player_dies at ULTIMAII.EXE 1000:0c62, which
// 12.1.4 kept apart). That hides a named routine inside a bigger one and leaves its port-ledger
// row without a function. For each "function:" entry where no function starts, this splits it
// out of the function that swallowed it and rebuilds that function around it. Plain names are
// left alone: many name blocks inside a function, which analysis is right to merge.
// A stub made of optional NOPs and one JMP or CALL that leads to a restored function becomes
// a thunk of it again, as analysis would have made it (e.g. ULTIMAII.EXE 228d -> player_dies).
// Args: <symbolsDir>
//@category Ultima1

import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;
import ghidra.program.model.listing.Instruction;
import ghidra.program.model.listing.InstructionIterator;
import ghidra.program.model.symbol.Reference;
import ghidra.program.model.symbol.SourceType;

import java.io.File;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

public class KeepFunctions extends GhidraScript {

    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        if (args.length < 1) return;
        File csv = new File(args[0], currentProgram.getName() + ".csv");
        if (!csv.isFile()) return;

        Map<Address, String> named = new LinkedHashMap<>();
        for (String line : Files.readAllLines(csv.toPath())) {
            line = line.trim();
            if (line.isEmpty() || line.startsWith("#")) continue;
            String[] p = line.split(",", 3);
            if (p.length < 2 || !p[1].trim().startsWith("function:")) continue;
            Address addr = currentProgram.getAddressFactory().getAddress(p[0].trim());
            if (addr != null) named.put(addr, p[1].trim().substring(9));
        }

        // Entry addresses, not Function objects: a later split can rebuild an earlier one.
        List<Address> restored = new ArrayList<>();
        for (Map.Entry<Address, String> e : named.entrySet()) {
            if (getFunctionAt(e.getKey()) != null) continue;
            if (split(e.getKey(), e.getValue())) restored.add(e.getKey());
            else printerr("KeepFunctions: could not start " + e.getValue() + " at " + e.getKey());
        }

        int thunks = 0;
        for (Address entry : restored) {
            for (Reference r : getReferencesTo(entry)) {
                Function from = getFunctionContaining(r.getFromAddress());
                if (from != null && !from.getEntryPoint().equals(entry) && makeThunk(from)) thunks++;
            }
        }
        println("KeepFunctions: restored " + restored.size() + " " + restored + ", thunks " + thunks);
    }

    // Starts a function at addr. If addr lies inside another function, that function is removed,
    // the new one is created first, and the old one is rebuilt so its body stops short of it.
    private boolean split(Address addr, String name) throws Exception {
        if (getInstructionAt(addr) == null) {
            if (getInstructionContaining(addr) != null) return false;   // mid-instruction
            if (!disassemble(addr)) return false;
        }
        Function outer = getFunctionContaining(addr);
        Address outerEntry = null;
        String outerName = null;
        SourceType outerSource = null;
        if (outer != null) {
            outerEntry = outer.getEntryPoint();
            outerName = outer.getName();
            outerSource = outer.getSymbol().getSource();
            removeFunction(outer);
        }
        Function f = createFunction(addr, null);
        if (f != null) f.setName(name, SourceType.USER_DEFINED);
        if (outerEntry != null) {
            Function again = createFunction(outerEntry, null);
            if (again == null) printerr("KeepFunctions: could not rebuild " + outerName + " at " + outerEntry);
            else if (outerSource != SourceType.DEFAULT) again.setName(outerName, outerSource);
        }
        return f != null;
    }

    // A function made only of NOPs and one JMP or CALL to another function's entry is a thunk of it.
    private boolean makeThunk(Function f) throws Exception {
        if (f.isThunk()) return false;
        Instruction only = null;
        InstructionIterator it = currentProgram.getListing().getInstructions(f.getBody(), true);
        while (it.hasNext()) {
            Instruction i = it.next();
            if (i.getMnemonicString().equals("NOP")) continue;
            if (only != null) return false;   // more than one real instruction
            only = i;
        }
        if (only == null) return false;
        String m = only.getMnemonicString();
        if (!m.equals("JMP") && !m.equals("CALL")) return false;
        Address[] flows = only.getFlows();
        if (flows.length != 1) return false;
        Function target = getFunctionAt(flows[0]);
        if (target == null || target == f) return false;
        f.setThunkedFunction(target);
        return true;
    }
}
