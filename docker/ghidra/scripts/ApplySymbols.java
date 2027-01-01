// Pre-analysis script: apply names/comments from <symbolsDir>/<program>.csv.
// Runs BEFORE auto-analysis, so new function entries seed the disassembler
// (e.g. code only reachable through a computed jump that Ghidra can't follow).
// Args: <symbolsDir>
// CSV format: address,name[,comment]   (# starts a comment line)
//   name "label:foo" = disassemble + label only, no function (for jump targets such as dispatch stubs)
//   name "function:foo" = a function like any other, which KeepFunctions.java keeps apart after analysis
//@category Ultima1

import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;
import ghidra.program.model.symbol.SourceType;

import java.io.File;
import java.nio.file.Files;

public class ApplySymbols extends GhidraScript {

    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        if (args.length < 1) return;
        File csv = new File(args[0], currentProgram.getName() + ".csv");
        if (!csv.isFile()) { println("No symbol file " + csv); return; }

        int applied = 0;
        for (String line : Files.readAllLines(csv.toPath())) {
            line = line.trim();
            if (line.isEmpty() || line.startsWith("#")) continue;
            String[] p = line.split(",", 3);
            if (p.length < 2) continue;
            Address addr = currentProgram.getAddressFactory().getAddress(p[0].trim());
            if (addr == null) { printerr("Bad address: " + p[0]); continue; }
            String name = p[1].trim();

            // "label:name" = disassemble and label only (code reached by a jump, not a call)
            if (name.startsWith("label:")) {
                disassemble(addr);
                createLabel(addr, name.substring(6), true, SourceType.USER_DEFINED);
                if (p.length > 2 && !p[2].isBlank()) setPlateComment(addr, p[2].trim());
                applied++;
                continue;
            }

            // "function:name" = a function that must stay one after analysis (see KeepFunctions.java)
            if (name.startsWith("function:")) name = name.substring(9);

            Function f = getFunctionAt(addr);
            if (f == null) {
                disassemble(addr);
                f = createFunction(addr, name);
            }
            if (f != null) f.setName(name, SourceType.USER_DEFINED);
            else createLabel(addr, name, true, SourceType.USER_DEFINED);
            if (p.length > 2 && !p[2].isBlank()) setPlateComment(addr, p[2].trim());
            applied++;
        }
        println("Applied " + applied + " symbols from " + csv);
    }
}
